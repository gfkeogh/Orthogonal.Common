using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Azure.Cosmos.Table;

namespace Orthogonal.Common.Azure
{
	/// <summary>
	/// A utility class that serializes class instance objects to-and-from rows in a
	/// schema-less database that is backed by Azure Table storage.
	/// </summary>
	public class ObjectTableDb
	{
		static readonly TraceSource ts = new TraceSource(nameof(ObjectTableDb));
		readonly string _connect;
		string _tablePrefix = "ObjectTable";
		const string FillerPK = "PK";
		const string PKColumnName = "PartitionKey";
		const string RKColumnName = "RowKey";
		const string nil = "nil";
		static readonly XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
		/// <summary>
		/// The version number for the XML schema supported by export and import in this version of the library.
		/// </summary>
		public const int ExportVersion = 1;

		/// <summary>
		/// Constructs an object database using an Azure Storage connection string. The connection defines which Azure
		/// subscription and storage account will be used to hold the tables that are the backing storage for the database.
		/// </summary>
		/// <param name="storageConnectString">Azure Storage connection string.</param>
		/// <param name="tablePrefix">A prefix that is applied to all Azure Tables used as backing storage.
		/// The default value is <c>ObjectTable</c>.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="storageConnectString"/> is null.</exception>
		public ObjectTableDb(string storageConnectString, string tablePrefix = "ObjectTable")
		{
			_connect = storageConnectString ?? throw new ArgumentNullException(nameof(storageConnectString));
			_tablePrefix = tablePrefix ?? throw new ArgumentNullException(nameof(tablePrefix));
			_tablePrefix = MakeSafe(_tablePrefix, 28);
			if (_tablePrefix.Length == 0) throw new ArgumentException($"{nameof(tablePrefix)} does not contain any alphanumeric characters");
		}

		#region Public API

		/// <summary>
		/// Gets the Uri of the Azure table that is the backing storage for a class type.
		/// </summary>
		/// <typeparam name="T">The type of object to </typeparam>
		/// <returns>A Uri or null if the class type is not known.</returns>
		public async Task<Uri> GetTableUriAsync<T>() where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), true);
			return ti?.TableRef.Uri;
		}

		/// <summary>
		/// Saves an object into a row in the database. The row will be inserted or replaced.
		/// </summary>
		/// <typeparam name="T">The type of object being saved.</typeparam>
		/// <param name="source">The class instance to save. A null value is acceptable in which case
		/// nothing is saved and null is returned.</param>
		/// <returns>A reference to the <paramref name="source"/> object that was saved. If the source
		/// is null then nothing is savedd and null is returned.</returns>
		/// <remarks>The key(s) of the object being saved are determined by examining the properties of
		/// the object's Type.</remarks>
		public async Task<T> SaveAsync<T>(T source) where T : class, new()
		{
			if (source == null) return null;
			TypeInfo ti = await DemandTableAsync(typeof(T), false);
			DynamicTableEntity dte = ObjectToDte(source, ti);
			TableOperation op = TableOperation.InsertOrReplace(dte);
			TableResult tr = await ti.TableRef.ExecuteAsync(op);
			ts.TraceInformation($"Save<{typeof(T).Name}>({dte.PartitionKey},{dte.RowKey}) -> {tr.HttpStatusCode}");
			return source;
		}

		/// <summary>
		/// Saves a sequence of class instances into rows in the database. Rows will be inserted or replaced.
		/// </summary>
		/// <typeparam name="T">The type of object being saved.</typeparam>
		/// <param name="sources">An enumerable sequence of class instances to be saved.</param>
		/// <returns>The total number of objects saved.</returns>
		public async Task<int> SaveManyAsync<T>(IEnumerable<T> sources) where T : class, new()
		{
			if (sources == null) return 0;
			TypeInfo ti = await DemandTableAsync(typeof(T), false);
			int count = 0;
			// Outer grouping by PK
			var grpquery = sources.Select(s => ObjectToDte(s, ti)).GroupBy(d => d.PartitionKey).Select(x => new { PK = x.Key, Ents = x.ToArray() });
			foreach (var grp in grpquery)
			{
				// Inner grouping by max batch of entities
				const int BatchEnt = 50;
				var batquery = grp.Ents.Select((d, i) => new { Quot = i / BatchEnt, Ent = d }).GroupBy(x => x.Quot).Select(y => new { Quot = y.Key, Ents = y.Select(z => z.Ent).ToArray() });
				foreach (var bat in batquery)
				{
					var batch = new TableBatchOperation();
					foreach (var ent in bat.Ents)
					{
						batch.Add(TableOperation.InsertOrReplace(ent));
						++count;
					}
					ts.TraceInformation($"PutMany<{typeof(T).Name}>() {grp.PK} batch {batch.Count}");
					await ti.TableRef.ExecuteBatchAsync(batch);
				}
			}
			return count;
		}

		/// <summary>
		/// Reads an object from the database using a single primary key value.
		/// </summary>
		/// <typeparam name="T">The type of object to retrieve.</typeparam>
		/// <param name="key">An object providing the single primary key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table RowKey.</param>
		/// <returns>The single object with the specified primary key, or null if not found.</returns>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="key"/> value is null.</exception>
		/// <exception cref="ArgumentException">Thrown if the object type <typeparamref name="T"/> has more than one key property.</exception>
		public Task<T> ReadAsync<T>(object key) where T : class, new()
		{
			return InnerReadAsync<T>(null, key, 1);
		}

		/// <summary>
		/// Reads an object in the database using a compound key made from two values.
		/// </summary>
		/// <typeparam name="T">The type of object to retrieve.</typeparam>
		/// <param name="primaryKey">An object providing the first key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table PartitionKey.</param>
		/// <param name="secondaryKey">An object providing the second key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table RowKey.</param>
		/// <returns>The single object with the specified keys, or null if not found.</returns>
		/// <exception cref="ArgumentNullException">Thrown if any of the <paramref name="primaryKey"/> or <paramref name="secondaryKey"/> values arenull.</exception>
		/// <exception cref="ArgumentException">Thrown if the object type <typeparamref name="T"/> has more than one key property.</exception>
		public Task<T> ReadAsync<T>(object primaryKey, object secondaryKey) where T : class, new()
		{
			return InnerReadAsync<T>(primaryKey, secondaryKey, 2);
		}

		/// <summary>
		/// Deletes an object from the database using a single primary key value.
		/// </summary>
		/// <param name="key">An object providing the single primary key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table RowKey.</param>
		/// <returns>True if the object was deleted.</returns>
		public async Task<bool> DeleteAsync<T>(object key) where T : class, new()
		{
			return await InnerDeleteAsync<T>(null, key, 1);
		}

		/// <summary>
		/// Deletes an object from the database using a compound key made from two values.
		/// </summary>
		/// <typeparam name="T">The type of object to delete.</typeparam>
		/// <param name="primaryKey">An object providing the first key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table PartitionKey.</param>
		/// <param name="secondaryKey">An object providing the second key of the object to retrieve.
		/// The object is internally converted to a string used to search for a table RowKey.</param>
		/// <returns>True if the object was deleted.</returns>
		public async Task<bool> DeleteAsync<T>(object primaryKey, object secondaryKey) where T : class, new()
		{
			return await InnerDeleteAsync<T>(primaryKey, secondaryKey, 2);
		}

		/// <summary>
		/// Deletes all objects of a specified type from the database.
		/// </summary>
		/// <typeparam name="T">The type of object to delete.</typeparam>
		/// <returns>The number of objects deleted.</returns>
		public async Task<int> DeleteAllAsync<T>() where T : class, new()
		{
			return await InnerDeleteAll<T>();
		}

		/// <summary>
		/// Lists objects from the database in a sequence of <i>pages</i>.
		/// </summary>
		/// <typeparam name="T">The type of object to list.</typeparam>
		/// <param name="page">An object that tracks the progress of list processing and returns
		/// the results of each page.</param>
		/// <returns>A flag indicating if more pages of results are pending.</returns>
		public async Task<int> ListPagedAsync<T>(ListProgress<T> page) where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), false);
			if (ti == null)
			{
				ts.TraceInformation($"ListPaged<{typeof(T).Name}>({page.PageSize}) no type");
				page.Results = new T[0];
				page.Token = null;
				return 0;
			}
			var query = new TableQuery() { TakeCount = page.PageSize };
			var seg = await ti.TableRef.ExecuteQuerySegmentedAsync(query, page.Token);
			page.Results = seg.Results.Select(r => DteToObject<T>(r, ti)).ToArray();
			page.Token = seg.ContinuationToken;
			ts.TraceInformation($"ListPaged<{typeof(T).Name}>({page.PageSize}) -> {page.Results.Length} more {page.HasMorePages}");
			return page.Results.Length;
		}

		/// <summary>
		/// Lists all objects of a specified type, returning them as an array.
		/// </summary>
		/// <typeparam name="T">The type of object to list.</typeparam>
		/// <returns>An array of objects.</returns>
		public async Task<T[]> ListAllAsync<T>() where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), false);
			if (ti == null)
			{
				ts.TraceInformation($"List<{typeof(T).Name}>() no type");
				return new T[0];
			}
			var list = new List<T>();
			var query = new TableQuery();
			TableContinuationToken token = null;
			do
			{
				var seg = await ti.TableRef.ExecuteQuerySegmentedAsync(query, token);
				list.AddRange(seg.Results.Select(r => DteToObject<T>(r, ti)));
				token = seg.ContinuationToken;
			}
			while (token != null);
			ts.TraceInformation($"List<{typeof(T).Name}>() -> {list.Count}");
			return list.ToArray();
		}

		/// <summary>
		/// Lists objects that have primary/secondary key pair by the primary key.
		/// </summary>
		/// <typeparam name="T">The type of object to list.</typeparam>
		/// <param name="primaryKey">An object providing the primary key.</param>
		/// <returns>An array of objects.</returns>
		public async Task<T[]> ListByPrimaryKeyAsync<T>(object primaryKey) where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), false);
			if (ti == null)
			{
				ts.TraceInformation($"List<{typeof(T).Name}>({primaryKey}) no type");
				return new T[0];
			}
			if (ti.KeyProps.Length != 2) throw new ArgumentException($"Type {typeof(T).Name} does not have a primary/secondary key pair.");
			var list = new List<T>();
			var query = new TableQuery().Where(TableQuery.GenerateFilterCondition(PKColumnName, QueryComparisons.Equal, KeyEncode(ObjToInvString(primaryKey))));
			TableContinuationToken token = null;
			do
			{
				var seg = await ti.TableRef.ExecuteQuerySegmentedAsync(query, token);
				list.AddRange(seg.Results.Select(r => DteToObject<T>(r, ti)));
				token = seg.ContinuationToken;
			}
			while (token != null);
			ts.TraceInformation($"List<{typeof(T).Name}>({primaryKey}) -> {list.Count}");
			return list.ToArray();
		}

		/// <summary>
		/// Exports all rows in all tables to a stream as an XML document.
		/// </summary>
		/// <param name="output">The Stream to receive the backup XML.</param>
		/// <returns>The total number of rows exported.</returns>
		public async Task<int> ExportAsync(Stream output)
		{
			int count = 0;
			var settings = new XmlWriterSettings() { Indent = true };
			using (var writer = XmlWriter.Create(output, settings))
			{
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				// List all tables with the current prefix
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				var tablist = new List<CloudTable>();
				var token1 = new TableContinuationToken();
				do
				{
					var seg = await Client.ListTablesSegmentedAsync(_tablePrefix, token1);
					tablist.AddRange(seg.Results);
					token1 = seg.ContinuationToken;
				}
				while (token1 != null);
				ts.TraceInformation($"Export {_tablePrefix} list count {tablist.Count}");

				writer.WriteStartDocument();
				writer.WriteStartElement("export");
				writer.WriteAttributeString("version", ExportVersion.ToString());
				var t = GetType();
				var asm = t.Assembly;
				var an = asm.GetName();
				var info = new XElement("info",
					new XElement("machine", Environment.MachineName),
					new XElement("user", Environment.UserName),
					new XElement("domain", Environment.UserDomainName),
					new XElement("time", DateTime.Now),
					new XElement("libraryType", t.FullName),
					new XElement("libraryVersion", an.Version)
				);
				info.WriteTo(writer);
				//~~~~~~~~~~~~~~~~~~~~~~~~
				// Outer loop over tables
				//~~~~~~~~~~~~~~~~~~~~~~~~
				writer.WriteStartElement("tables");
				foreach (var table in tablist)
				{
					ts.TraceInformation($"Exporting {table.Name}");
					writer.WriteStartElement("table");
					writer.WriteAttributeString("name", table.Name);
					writer.WriteAttributeString("uri", table.Uri.AbsoluteUri);
					//~~~~~~~~~~~~~~~~~~~~~~
					// Inner loop over rows
					//~~~~~~~~~~~~~~~~~~~~~~
					var token2 = new TableContinuationToken();
					var query = new TableQuery();
					do
					{
						var seg = await table.ExecuteQuerySegmentedAsync(query, token2);
						foreach (var dte in seg.Results)
						{
							var row = new XElement("row",
								new XAttribute(nameof(DynamicTableEntity.PartitionKey), dte.PartitionKey),
								new XAttribute(nameof(DynamicTableEntity.RowKey), dte.RowKey),
								new XAttribute(nameof(DynamicTableEntity.Timestamp), dte.Timestamp),
								dte.Properties.Select(p => new XElement(p.Key, p.Value.PropertyAsObject))
							);
							row.WriteTo(writer);
						}
						token2 = seg.ContinuationToken;
					}
					while (token2 != null);
					writer.WriteEndElement();
				}
				writer.WriteEndElement();
				writer.WriteEndElement();
				writer.WriteEndDocument();
			}
			return count;
		}

		#endregion

		#region Object-DTE Conversion

		/// <summary>
		/// Property values of a source object are placed into a table entity's properties (columns).
		/// The 9 strongly-typed properties are used where they correspond to the source type, otherwise
		/// they are saved as invariant strings. Note that date/time values have special handling.
		/// </summary>
		static DynamicTableEntity ObjectToDte(object source, TypeInfo ti)
		{
			Type t = source.GetType();
			string pk = ti.KeyProps.Length == 1 ? FillerPK : ObjToInvString(ti.KeyProps[0].Prop.GetValue(source));
			int rkix = ti.KeyProps.Length == 1 ? 0 : 1;
			string rk = ObjToInvString(ti.KeyProps[rkix].Prop.GetValue(source));
			var dte = new DynamicTableEntity(KeyEncode(pk), KeyEncode(rk));
			foreach (var dataprop in ti.DataProps)
			{
				object rawval = dataprop.GetValue(source);
				EntityProperty ep = null;
				if (rawval == null) continue;
				if (rawval is bool b)
				{
					ep = EntityProperty.GeneratePropertyForBool(b);
				}
				else if (rawval is byte[] buffer)
				{
					ep = EntityProperty.GeneratePropertyForByteArray(buffer);
				}
				else if (rawval is string[] ss)
				{
					var attrNil = new XAttribute(xsi + nil, true);
					var elem = new XElement("ss",
						ss.Any(s => s == null) ? new XAttribute(XNamespace.Xmlns + nameof(xsi), xsi) : null,    // Only add the xsi attribute if any values are null
						ss.Select(s => new XElement("s", s, s != null ? null : attrNil))
					);
					ep = EntityProperty.GeneratePropertyForString(elem.ToString(SaveOptions.DisableFormatting));
				}
				else if (rawval is Guid g)
				{
					ep = EntityProperty.GeneratePropertyForGuid(g);
				}
				else if (rawval is double d)
				{
					ep = EntityProperty.GeneratePropertyForDouble(d);
				}
				else if (rawval is int i)
				{
					ep = EntityProperty.GeneratePropertyForInt(i);
				}
				else if (rawval is long l)
				{
					ep = EntityProperty.GeneratePropertyForLong(l);
				}
				else if (rawval is string str)
				{
					ep = EntityProperty.GeneratePropertyForString(str);
				}
				else if (rawval is DateTime dt)
				{
					string rounddt = XmlConvert.ToString(dt, XmlDateTimeSerializationMode.RoundtripKind);
					ep = EntityProperty.GeneratePropertyForString(rounddt);
				}
				else if (rawval is DateTimeOffset dto)
				{
					string rounddto = XmlConvert.ToString(dto);
					ep = EntityProperty.GeneratePropertyForString(rounddto);
				}
				else
				{
					string invariant = ObjToInvString(rawval);
					ep = EntityProperty.GeneratePropertyForString(invariant);
				}
				dte.Properties.Add(dataprop.Prop.Name, ep);
			}
			return dte;
		}

		/// <summary>
		/// Property values of a table entity are set back in the original source object type's properties.
		/// The 9 strongly-typed entity property types are used where they correspond to the target
		/// property type, otherwise they are converted back from an invariant string.
		/// </summary>
		static T DteToObject<T>(DynamicTableEntity dte, TypeInfo ti) where T : class, new()
		{
			var target = new T();
			var t = typeof(T);
			// Getting the key(s) must be done manually
			if (ti.KeyProps.Length == 1)
			{
				var targetProp = t.GetProperty(ti.KeyProps[0].Prop.Name);
				targetProp.SetValue(target, InvStringToObj(dte.RowKey, targetProp.PropertyType));
			}
			else
			{
				var pkProp = t.GetProperty(ti.KeyProps[0].Prop.Name);
				pkProp.SetValue(target, InvStringToObj(dte.PartitionKey, pkProp.PropertyType));
				var rkProp = t.GetProperty(ti.KeyProps[1].Prop.Name);
				rkProp.SetValue(target, InvStringToObj(dte.RowKey, rkProp.PropertyType));
			}
			// Now we can loop over the plain data properties
			foreach (PropInfo pi in ti.DataProps)
			{
				var ep = dte.Properties.FirstOrDefault(p => p.Key == pi.Prop.Name);
				if (ep.Key == null) continue;
				var targetProp = t.GetProperty(ep.Key);
				object val = null;
				if (targetProp.PropertyType == typeof(bool) || targetProp.PropertyType == typeof(bool?))
				{
					val = ep.Value.BooleanValue.Value;
				}
				else if (targetProp.PropertyType == typeof(byte[]))
				{
					val = ep.Value.BinaryValue;
				}
				else if (targetProp.PropertyType == typeof(string[]))
				{
					var elem = XElement.Parse(ep.Value.StringValue);
					val = elem.Elements("s").Select(e => (bool?)e.Attribute(xsi + nil) == true ? null : (string)e).ToArray();
				}
				else if (targetProp.PropertyType == typeof(Guid) || targetProp.PropertyType == typeof(Guid?))
				{
					val = ep.Value.GuidValue.Value;
				}
				else if (targetProp.PropertyType == typeof(double) || targetProp.PropertyType == typeof(double?))
				{
					val = ep.Value.DoubleValue.Value;
				}
				else if (targetProp.PropertyType == typeof(int) || targetProp.PropertyType == typeof(int?))
				{
					val = ep.Value.Int32Value.Value;
				}
				else if (targetProp.PropertyType == typeof(long) || targetProp.PropertyType == typeof(long?))
				{
					val = ep.Value.Int64Value.Value;
				}
				else if (targetProp.PropertyType == typeof(string))
				{
					val = ep.Value.StringValue;
				}
				else if (targetProp.PropertyType == typeof(DateTime) || targetProp.PropertyType == typeof(DateTime?))
				{
					val = XmlConvert.ToDateTime(ep.Value.StringValue, XmlDateTimeSerializationMode.RoundtripKind);
				}
				else if (targetProp.PropertyType == typeof(DateTimeOffset) || targetProp.PropertyType == typeof(DateTimeOffset?))
				{
					val = XmlConvert.ToDateTimeOffset(ep.Value.StringValue);
				}
				else
				{
					val = InvStringToObj(ep.Value.StringValue, targetProp.PropertyType);
				}
				targetProp.SetValue(target, val);
			}
			return target;
		}

		#endregion

		#region Private Members

		/// <summary>
		/// Retrieves a table row with the specified Partition and Row keys. The keys are used to retrieve
		/// a table row which has its property values copied into corresponding properties of the class
		/// instance to be returned.
		/// </summary>
		async Task<T> InnerReadAsync<T>(object key1, object key2, int keyCount) where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), true);
			if (ti == null)
			{
				ts.TraceInformation($"Read<{typeof(T).Name}>({key1},{key2},{keyCount}) no type");
				return default(T);
			}
			var tup = GetKeyValues(key1, key2, keyCount, ti);
			var op = TableOperation.Retrieve(tup.Item1, tup.Item2);
			var tr = await ti.TableRef.ExecuteAsync(op);
			var dte = (DynamicTableEntity)tr.Result;
			if (dte == null)
			{
				ts.TraceInformation($"Read<{typeof(T).Name}>({key1},{key2},{keyCount}) not found");
				return default(T);
			}
			T result = DteToObject<T>(dte, ti);
			ts.TraceInformation($"Read<{typeof(T).Name}>({key1},{key2},{keyCount}) -> {tr.HttpStatusCode}");
			return result;
		}

		/// <summary>
		/// Attempts to retreive and row and delete it.
		/// </summary>
		async Task<bool> InnerDeleteAsync<T>(object key1, object key2, int keyCount) where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), true);
			if (ti == null)
			{
				ts.TraceInformation($"Delete<{typeof(T).Name}>({key1},{key2},{keyCount}) no type");
				return false;
			}
			var tup = GetKeyValues(key1, key2, keyCount, ti);
			var op = TableOperation.Retrieve(tup.Item1, tup.Item2);
			var tr = await ti.TableRef.ExecuteAsync(op);
			var dte = (DynamicTableEntity)tr.Result;
			if (dte == null) return false;
			op = TableOperation.Delete(dte);
			tr = await ti.TableRef.ExecuteAsync(op);
			ts.TraceInformation($"Delete<{typeof(T).Name}>({key1},{key2},{keyCount}) -> {tr.HttpStatusCode}");
			return tr.HttpStatusCode == (int)HttpStatusCode.NoContent;
		}

		/// <summary>
		/// Queries a table for a type, deleting a segment of rows in groups by partition key.
		/// </summary>
		async Task<int> InnerDeleteAll<T>() where T : class, new()
		{
			TypeInfo ti = await DemandTableAsync(typeof(T), true);
			if (ti == null)
			{
				ts.TraceInformation($"DeleteAll<{typeof(T).Name}>() no type");
				return 0;
			}
			var query = new TableQuery().Select(new string[] { PKColumnName, RKColumnName });
			int count = 0;
			TableContinuationToken token = null;
			do
			{
				var seg = await ti.TableRef.ExecuteQuerySegmentedAsync(query, token);
				var pkquery = seg.Results.GroupBy(r => r.PartitionKey).Select(g => new { PK = g.Key, Rows = g.ToArray() }).ToArray();
				foreach (var pkgrp in pkquery)
				{
					var batchQuery = pkgrp.Rows.Select((r, i) => new { Row = r, Bix = i / 50 }).GroupBy(x => x.Bix).Select(y => new { y.Key, BatchRows = y.Select(z => z.Row).ToArray() }).ToArray();
					foreach (var bq in batchQuery)
					{
						var batch = new TableBatchOperation();
						foreach (var row in bq.BatchRows)
						{
							batch.Add(TableOperation.Delete(row));
						}
						count += batch.Count;
						await ti.TableRef.ExecuteBatchAsync(batch);
						ts.TraceInformation($"DeleteAll<{typeof(T).Name}>() {pkgrp.PK} batch {pkgrp.Rows.Length}");
					}
				}
				token = seg.ContinuationToken;
			}
			while (token != null);
			return count;
		}

		/// <summary>
		/// Demands detailed type and property information about a specific type from a cached list,
		/// creating a new entry as needed. Note that the underlying table name is constructed
		/// from three parts: (1) A standard prefix (2) A truncated class name (3) A 4-digit hash made from the
		/// class name and the name and types of all properties.
		/// </summary>
		async Task<TypeInfo> DemandTableAsync(Type type, bool readOnly)
		{
			// Return any cached type
			var ti = TableList.FirstOrDefault(x => x.Type == type);
			if (ti != null) return ti;
			// Don't create a table if not found only reading
			if (ti == null && readOnly) return null;
			// Cache a new type
			PropertyInfo[] allprops = type.GetProperties();
			PropertyInfo[] goodprops = (from p in type.GetProperties()
										let conv = TypeDescriptor.GetConverter(p.PropertyType)
										where p.CanRead && p.CanWrite && (p.PropertyType == typeof(byte[]) || p.PropertyType == typeof(string[]) || conv.CanConvertFrom(typeof(string)) && conv.CanConvertTo(typeof(string)))
										select p).ToArray();
			var badprops = allprops.Except(goodprops).ToArray();
			if (badprops.Length > 0)
			{
				string join = string.Join(",", badprops.Select(p => $"{p.Name}<{p.PropertyType.Name}>"));
				throw new InvalidOperationException($"Type {type.Name} contains properties that cannot be processed: [{join}]");
			}
			PropInfo[] alldescs = (from p in goodprops
								   let attr = p.GetCustomAttribute<DataObjectFieldAttribute>()
								   select new PropInfo(ti, p, attr?.PrimaryKey, attr?.IsIdentity, attr?.IsNullable, attr?.Length)).ToArray();
			PropInfo[] keydescs = FindBestKeyProperties(alldescs);
			if (keydescs.Length == 0)
			{
				throw new InvalidOperationException($"Type {type.Name} does not contain any properties that can be used as keys");
			}
			if (keydescs.Length > 2)
			{
				throw new NotImplementedException($"Type {type.Name} has {ti.KeyProps.Length} key properties. Only 1 or 2 key properties are allowed.");
			}
			string propjoin = string.Join("+", goodprops.OrderBy(p => p.Name).Select(p => $"{p.Name}|{p.PropertyType.FullName}"));
			string shortname = MakeSafe(type.Name, 28);
			string sig = Hash4Dig(propjoin);
			ti = new TypeInfo
			{
				Type = type,
				Signature = sig,
				KeyProps = keydescs,
				DataProps = alldescs.Except(keydescs).ToArray(),
				TableRef = Client.GetTableReference(_tablePrefix + shortname + sig)
			};
			bool created = await ti.TableRef.CreateIfNotExistsAsync();
			ts.TraceInformation($"Demand {ti} ({created})");
			TableList.Add(ti);
			return ti;
		}

		/// <summary>
		/// Finds the explicitly annotated key properties of a type, otherwise make a
		/// guess about which property is most likely to be a primary key.
		/// </summary>
		static PropInfo[] FindBestKeyProperties(IEnumerable<PropInfo> props)
		{
			// Explicit
			PropInfo[] keyprops = props.Where(p => p.IsPrimary == true).ToArray();
			if (keyprops.Length > 0) return keyprops;
			// Guess
			keyprops = props.Where(pd => pd.Prop.Name == "Id").ToArray();
			if (keyprops.Length == 1) return keyprops;
			keyprops = props.Where(pd => pd.Prop.PropertyType == typeof(int)).ToArray();
			if (keyprops.Length == 1) return keyprops;
			keyprops = props.Where(pd => pd.Prop.PropertyType == typeof(long)).ToArray();
			if (keyprops.Length == 1) return keyprops;
			keyprops = props.Where(pd => pd.Prop.PropertyType == typeof(string)).ToArray();
			if (keyprops.Length == 1) return keyprops;
			// None
			return new PropInfo[0];
		}

		Tuple<string, string> GetKeyValues(object key1, object key2, int keyCount, TypeInfo ti)
		{
			if (ti.KeyProps.Length != keyCount) throw new ArgumentException($"Type {ti.Type.Name} key count mismatch (expected {ti.KeyProps.Length}, provided {keyCount})");
			if (keyCount == 1)
			{
				if (key2 == null) throw new ArgumentNullException("key");
			}
			else
			{
				if (key1 == null) throw new ArgumentNullException("primaryKey");
				if (key2 == null) throw new ArgumentNullException("secondaryKey");
			}
			string pk = KeyEncode(ObjToInvString(key1)) ?? FillerPK;
			string rk = KeyEncode(ObjToInvString(key2));
			return Tuple.Create(pk, rk);
		}

		/// <summary>
		/// Stable hash a string to a string of 4 digits.
		/// </summary>
		static string Hash4Dig(string value)
		{
			uint hash = 2166136261u;
			for (int i = 0; i < value.Length; i++)
			{
				hash ^= value[i];
				hash = hash * 16777619;
				hash = (1664525 * hash) + 1013904223;
			}
			return (hash % 10000).ToString("D4");
		}

		static string ObjToInvString(object value)
		{
			if (value == null) return null;
			var conv = TypeDescriptor.GetConverter(value);
			return conv.ConvertToInvariantString(value);
		}

		static object InvStringToObj(string value, Type targetType)
		{
			if (value == null) return null;
			var conv = TypeDescriptor.GetConverter(targetType);
			return conv.ConvertFromInvariantString(value);
		}

		static string KeyEncode(string value)
		{
			if (value == null) return null;
			return Regex.Replace(value, "[\x00-\x1f\x7f-\x9f\\\\/#?%+]", m => $"+{((int)m.Value[0]).ToString("X2")}");
		}

		static string KeyDecode(string value)
		{
			if (value == null) return null;
			return Regex.Replace(value, "(\\+[0-9A-F]{2})", m => ((char)(Convert.ToByte(m.Groups[0].Value.Substring(1), 16))).ToString());
		}

		static string MakeSafe(string value, int maxlen)
		{
			string s = Regex.Replace(value, "[^a-zA-Z0-9]", "");
			if (s.Length > maxlen)
			{
				s = s.Substring(0, maxlen);
			}
			return s;
		}

		#endregion

		#region Lazy Members

		CloudStorageAccount _account;
		CloudStorageAccount Account
		{
			get
			{
				return LazyInitializer.EnsureInitialized(ref _account, () =>
				{
					var account = CloudStorageAccount.Parse(_connect);
					ts.TraceInformation($"Lazy account {account}");
					return account;
				});
			}
		}

		CloudTableClient _client;
		CloudTableClient Client
		{
			get
			{
				return LazyInitializer.EnsureInitialized(ref _client, () =>
				{
					var client = Account.CreateCloudTableClient();
					ts.TraceInformation($"Lazy client {client}");
					return client;
				});
			}
		}

		List<TypeInfo> _map;
		List<TypeInfo> TableList
		{
			get
			{
				return LazyInitializer.EnsureInitialized(ref _map, () =>
				{
					ts.TraceInformation("Lazy type list");
					return new List<TypeInfo>();
				});
			}
		}

		#endregion

		#region Private Classes

		sealed class TypeInfo
		{
			public Type Type { get; set; }
			public string Signature { get; set; }
			public PropInfo[] DataProps { get; set; }
			public PropInfo[] KeyProps { get; set; }
			public CloudTable TableRef { get; set; }
			public override string ToString()
			{
				string keyjoin = string.Join(",", KeyProps.Select(k => k.Prop.Name));
				string datajoin = string.Join(",", DataProps.Select(k => k.Prop.Name));
				return $"({Type.Name},{Signature},{TableRef.Name},[{keyjoin}],[{datajoin}])";
			}
		}

		sealed class PropInfo
		{
			public PropInfo(TypeInfo parent, PropertyInfo prop, bool? isPrimary, bool? isIdentity, bool? isNullable, int? byteLength)
			{
				Parent = parent;
				Prop = prop;
				IsPrimary = isPrimary;
				IsIdentity = isIdentity;
				IsNullable = isNullable;
				ByteLength = byteLength;
			}
			public TypeInfo Parent { get; }
			public PropertyInfo Prop { get; }
			public bool? IsPrimary { get; }
			public bool? IsIdentity { get; }
			public bool? IsNullable { get; }
			public int? ByteLength { get; }
			public object GetValue(object source)
			{
				return Prop.GetValue(source);
			}
			public override string ToString()
			{
				return $"({Prop.Name},{Prop.PropertyType.Name},{IsPrimary},{IsIdentity},{IsNullable},{ByteLength})";
			}
		}

		#endregion
	}

	/// <summary>
	/// A class that encapsulates the progress and results of multiple calls to <see cref="ObjectTableDb.ListPagedAsync{T}(ListProgress{T})"/>.
	/// </summary>
	/// <typeparam name="T">The type of object being listed.</typeparam>
	public sealed class ListProgress<T>
	{
		/// <summary>
		/// Constructs a ListProgress class optionally specifying the maximum number of results per page.
		/// </summary>
		/// <param name="pageSize">The maximum number of results per page. Default is 50.</param>
		public ListProgress(int pageSize = 50)
		{
			PageSize = pageSize;
		}
		/// <summary>
		/// Gets the maximum number of objects to return in one page.
		/// </summary>
		public int PageSize { get; }
		/// <summary>
		/// An array of objects containing the results of one segment call.
		/// </summary>
		public T[] Results { get; set; }
		/// <summary>
		/// Gets a flag indicating if there are more pages of results to retrieve.
		/// </summary>
		public bool HasMorePages
		{
			get { return Token != null; }
		}
		/// <summary>
		/// A continuation token internal to multi-call processing. Do not alter.
		/// </summary>
		[CLSCompliant(false)]
		public TableContinuationToken Token { get; set; }
	}
}
