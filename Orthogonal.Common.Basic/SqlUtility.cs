using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A class of miscellaneous utility methods related to SQL Server databases.
	/// </summary>
	public sealed class SqlUtility
	{
		/// <summary>
		/// Backup all or selected tables in a database to streams as XML documents.
		/// </summary>
		/// <param name="adoConnect">The ADO.NET connection string.</param>
		/// <param name="tableCallback">A callback function that converts a table name to a <see cref="Stream"/> into which
		/// the table will be written as XML.</param>
		/// <param name="includeTableNames">An optional params array of table names to process. If the array is null or
		/// zero-length then all tables are processed.</param>
		/// <remarks>The <paramref name="tableCallback"/> function returns <see cref="Stream"/> implementions of its choice
		/// to receive the XML backup of the tables. It may typically be a set of distinct file streams, or a set of streams
		/// that build entries in a zip archive file.</remarks>
		public void BackupToXml(string adoConnect, Func<string, Stream> tableCallback, params string[] includeTableNames)
		{
			includeTableNames = includeTableNames ?? new string[0];
			using (var connect = new SqlConnection(adoConnect))
			{
				connect.Open();
				// Get the optionally filtered set of table names to process.
				string[] restricts = new string[] { null, null, null, "BASE TABLE" };
				string[] tableNames = connect.GetSchema("Tables", restricts)
					.Rows.Cast<DataRow>()
					.Select(r => (string)r[2]).Where(s => !s.StartsWith("sys"))
					.Where(n => includeTableNames.Length == 0 || includeTableNames.Contains(n))
					.ToArray();
				// Outer loop through each table.
				foreach (string tableName in tableNames.OrderBy(t => t))
				{
					XmlWriterSettings settings = new XmlWriterSettings() { Indent = true };
					using (Stream stream = tableCallback(tableName))
					using (var writer = XmlWriter.Create(stream, settings))
					{
						writer.WriteStartDocument();
						restricts = new string[] { null, null, tableName, null };
						var cols = connect.GetSchema("Columns", restricts).Rows.Cast<DataRow>().OrderBy(r => (int)r[4])
							.Select(r => new { Name = (string)r[3], IsNullable = (string)r[6] == "YES", Type = (string)r[7], Maxlen = r.IsNull(8) ? (int?)null : (int)r[8] })
							.ToArray();
						writer.WriteStartElement("table");
						writer.WriteAttributeString("name", tableName);
						var schelem = new XElement("columns", from c in cols select new XElement("column",
								 new XAttribute("name", c.Name),
								 new XAttribute("type", c.Type),
								 c.IsNullable ? new XAttribute("nullable", true) : null,
								 c.Maxlen == null ? null : new XAttribute("maxlen", c.Maxlen.Value)
							 )
						);
						schelem.WriteTo(writer);
						writer.WriteStartElement("rows");
						// Inner loop through a table's rows.
						using (var command = new SqlCommand($"SELECT * FROM [{tableName}]", connect))
						using (var reader = command.ExecuteReader())
						{
							while (reader.Read())
							{
								var rowelem = new XElement("row",
									cols.Select((c, i) => reader.IsDBNull(i) ? null : ToColElem(c.Name, reader[i])
									)
								);
								rowelem.WriteTo(writer);
							}
						}
						writer.WriteEndElement();   // end rows
						writer.WriteEndElement();   // end table
						writer.WriteEndDocument();
					}
				}
			}
		}

		/// <summary>
		/// Convert an object into a backup column element. Certain problematic types have special handling.
		/// </summary>
		static XElement ToColElem(string name, object value)
		{
			if (value is byte[])
			{
				value = Convert.ToBase64String((byte[])value);
			}
			return new XElement("col", new XAttribute("name", name), value);
		}
	}
}
