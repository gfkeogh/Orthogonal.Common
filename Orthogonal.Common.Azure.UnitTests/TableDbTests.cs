using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Azure.UnitTests.MockClasses;

namespace Orthogonal.Common.Azure.UnitTests
{
	[TestClass]
	public class TableDbTests
	{
		public TestContext TestContext { get; set; }
		Random rand = new Random();

		[TestMethod]
		[Description("Roundtrip a class with standard supported properties")]
		public void T10_Save_Read_Standard()
		{
			var store = MakeDb();
			var cas = new StandardData()
			{
				Id = rand.Next(),
				Name = RandString(1, 20),
				Bignum = RandLong(),
				Doubler = rand.NextDouble(),
				Flag = rand.NextDouble() > 0.5,
				Num = rand.Next(),
				Uid = Guid.NewGuid(),
				Buffer = RandBuffer(1, 32),
				TimeNow = DateTime.Now,
				TimeUtc = DateTime.UtcNow,
				TimeMade = new DateTime(1999, 12, 31, 1, 22, 33, DateTimeKind.Utc),
				TimeoffNow = DateTimeOffset.Now,
				TimeoffUtc = DateTimeOffset.UtcNow,
				Goodie = new GoodConvertClass()
				{
					Id = rand.Next(),
					Name = RandString(1, 20)
				}
			};
			var cas2 = store.SaveAsync(cas).Result;
			Log($"After put -> {cas2}");
			Uri address = store.GetTableUriAsync<StandardData>().Result;
			Log($"store address -> {address}");

			var cas3 = store.ReadAsync<StandardData>("NotFound").Result;
			Assert.IsNull(cas3);
			cas3 = store.ReadAsync<StandardData>(cas.Id).Result;
			Assert.AreEqual(cas.Id, cas3.Id);
			Assert.AreEqual(cas.Name, cas3.Name);
			Assert.AreEqual(cas.Bignum, cas3.Bignum);
			Assert.AreEqual(cas.Doubler, cas3.Doubler);
			Assert.AreEqual(cas.Flag, cas3.Flag);
			Assert.AreEqual(cas.Num, cas3.Num);
			Assert.AreEqual(cas.Uid, cas3.Uid);
			Assert.IsTrue(CompareBuffer(cas.Buffer, cas3.Buffer));
			Assert.AreEqual(cas.TimeNow, cas3.TimeNow);
			Assert.AreEqual(cas.TimeUtc, cas3.TimeUtc);
			Assert.AreEqual(cas.TimeMade, cas3.TimeMade);
			Assert.AreEqual(cas.TimeoffNow, cas3.TimeoffNow);
			Assert.AreEqual(cas.TimeoffUtc, cas3.TimeoffUtc);
			Assert.AreEqual(cas.Goodie.ToString(), cas3.Goodie.ToString());

			cas = new StandardData() { Id = rand.Next() };
			cas2 = store.SaveAsync(cas).Result;

			cas = new StandardData() { Id = rand.Next() };
			cas2 = store.SaveAsync(cas).Result;

			var list = store.ListAllAsync<StandardData>().Result;
			Assert.AreEqual(3, list.Length);

			bool deleted = store.DeleteAsync<StandardData>(cas2.Id).Result;
			Assert.IsTrue(deleted);
			list = store.ListAllAsync<StandardData>().Result;
			Assert.AreEqual(2, list.Length);
		}

		[TestMethod]
		public void T20_Save_Read_All()
		{
			var store = MakeDb();
			var ca = new AllData()
			{
				Id = rand.Next(),
				TheByte = (byte)rand.Next(),
				TheDouble = rand.NextDouble(),
				TheFloat = (float)rand.NextDouble(),
				TheGuid = Guid.NewGuid(),
				TheLong = RandLong(),
				TheSByte = (sbyte)rand.Next(),
				TheShort = (short)rand.Next(),
				TheString = RandString(1, 30),
				TheStrings = Enumerable.Range(0, rand.Next(1,7)).Select(n => RandString(1,10)).ToArray(),
				TheUInt = (uint)rand.Next(),
				TheULong = (ulong)RandLong(),
				TheUShort = (ushort)rand.Next(),
				TheTime = DateTime.Now.AddSeconds(rand.Next(1, 100000)),
				TheTimeOffset = DateTimeOffset.Now.AddSeconds(rand.Next(1, 100000)),
				Goody = new GoodConvertClass()
				{
					Id = rand.Next(),
					Name = RandString(1, 20)
				}
			};
			var ca2 = store.SaveAsync(ca).Result;
			var ca3 = store.ReadAsync<AllData>(ca.Id).Result;
			Assert.AreEqual(ca.Id, ca3.Id);
			Assert.AreEqual(ca.TheByte, ca3.TheByte);
			Log($"double diff {ca.TheDouble - ca3.TheDouble}");
			Assert.IsTrue(Math.Abs(ca.TheDouble - ca3.TheDouble) < 1e-15);
			Assert.AreEqual(ca.TheDouble, ca3.TheDouble);
			Assert.AreEqual(ca.TheFloat, ca3.TheFloat);
			Assert.AreEqual(ca.TheGuid, ca3.TheGuid);
			Assert.AreEqual(ca.TheLong, ca3.TheLong);
			Assert.AreEqual(ca.TheSByte, ca3.TheSByte);
			Assert.AreEqual(ca.TheShort, ca3.TheShort);
			Assert.AreEqual(ca.TheString, ca3.TheString);
			Assert.IsTrue(CompareStringArrays(ca.TheStrings, ca3.TheStrings));
			Assert.AreEqual(ca.TheUInt, ca3.TheUInt);
			Assert.AreEqual(ca.TheULong, ca3.TheULong);
			Assert.AreEqual(ca.TheUShort, ca3.TheUShort);
			Assert.AreEqual(ca.TheTime, ca3.TheTime);
			Assert.AreEqual(ca.TheTimeOffset, ca3.TheTimeOffset);
			Assert.AreEqual(ca.Goody.ToString(), ca3.Goody.ToString());
		}

		[TestMethod]
		public void T30_Many_Person()
		{
			var doc = XDocument.Parse(File.ReadAllText("Person-2000.xml"));
			var persons = doc.Root.Elements().Select(e => new Person()
			{
				Role = (string)e.Attribute("Role"),
				Id = (int)e.Attribute("Id"),
				Name = (string)e.Attribute("Name"),
				Country = rand.NextDouble() > 0.9 ? null : (string)e.Attribute("Country"),
				Email = rand.NextDouble() > 0.9 ? null : (string)e.Attribute("Email"),
				Note = rand.NextDouble() > 0.4 ? null : (string)e.Attribute("Note"),
				Birthdate = rand.NextDouble() > 0.7 ? null : (DateTime?)e.Attribute("Birthdate"),
				Uid = rand.NextDouble() > 0.9 ? (Guid?)null : (Guid)e.Attribute("Uid"),
				Salary = rand.NextDouble() > 0.9 ? (decimal?)null : (decimal)e.Attribute("Salary")
			});
			var store = MakeDb();
			int count = store.SaveManyAsync(persons).Result;
			Log($"After save many -> {count}");

			var progress = new ListProgress<Person>(250);
			do
			{
				count = store.ListPagedAsync(progress).Result;
				string join = string.Join(" ", progress.Results.Select(r => r.Id));
				Log($"Segment {count} -> {join}");
			}
			while (progress.HasMorePages);

			var listall = store.ListAllAsync<Person>().Result;
			Assert.AreEqual(2000, listall.Length);
			Log($"List all -> {listall.Length}");
			Log($"  First -> {listall.First()}");
			Log($"  Last -> {listall.Last()}");

			string pk = "Human Resources";
			var hrpersons = store.ListByPrimaryKeyAsync<Person>(pk).Result;
			Log($"Listed {hrpersons.Length} Person objects with primary key '{pk}'");
			foreach (var hrperson in hrpersons)
			{
				Log($"  ListByPrimaryKey -> {hrperson}");
			}

			bool deleted = store.DeleteAsync<Person>("NoPrimary", "No Secondary").Result;
			Assert.IsFalse(deleted);
			var delitem = listall[rand.Next(0, listall.Length)];
			deleted = store.DeleteAsync<Person>(delitem.Role, delitem.Id).Result;
			Assert.IsTrue(deleted);
			deleted = store.DeleteAsync<Person>(delitem.Role, delitem.Id).Result;
			Assert.IsFalse(deleted);
			listall = store.ListAllAsync<Person>().Result;
			Assert.AreEqual(1999, listall.Length);
		}

		[TestMethod]
		public void T40_Delete_All_Person()
		{
			var store = MakeDb();
			var list = store.ListAllAsync<Person>().Result;
			Log($"Starting with {list.Length} persons");
			int count = store.DeleteAllAsync<Person>().Result;
			Log($"Delete count {count}");
			list = store.ListAllAsync<Person>().Result;
			Log($"Finishing with {list.Length} persons");
		}

		[TestMethod]
		public void T50_Export()
		{
			var store = MakeDb();
			using (var output = new FileStream(@"K:\temp\zz_export.xml", FileMode.Create, FileAccess.Write))
			{
				int count = store.ExportAsync(output).Result;
			}
		}

		[TestMethod]
		[ExpectedException(typeof(InvalidOperationException))]
		public void T90_Bad_Class()
		{
			var store = MakeDb();
			var baddie = new BadParent()
			{
				Id = rand.Next(),
				Baddie = new BadConvertClass()
				{
					 Name = RandString(1,20),
					 Measurement = rand.NextDouble(),
					 Uid = Guid.NewGuid()
				}
			};
			try
			{
				var baddie2 = store.SaveAsync(baddie).Result;
			}
			catch (InvalidOperationException ex)
			{
				Assert.AreEqual("Type ClassBadOwner contains properties that cannot be processed: [Baddie<ClassConvBad>]", ex.Message);
			}
		}

		ObjectTableDb MakeDb()
		{
			string azname = Environment.GetEnvironmentVariable("AZNAME");
			string azkey = Environment.GetEnvironmentVariable("AZKEY");
			string connect = $"DefaultEndpointsProtocol=https;AccountName={azname};AccountKey={azkey};TableEndpoint=https://{azname}.table.core.windows.net/;";
			return new ObjectTableDb(connect, "TestTable");
		}

		byte[] RandBuffer(int minlen, int maxlen)
		{
			byte[] buff = new byte[rand.Next(minlen, maxlen + 1)];
			rand.NextBytes(buff);
			return buff;
		}

		string RandString(int minlen, int maxlen)
		{
			return new string(
				Enumerable.Range(0, rand.Next(minlen, maxlen + 1)).Select(n => (char)(rand.Next(32, 128))).ToArray()
			);
		}

		long RandLong()
		{
			return BitConverter.ToInt64(RandBuffer(8, 8), 0);
		}

		bool CompareBuffer(byte[] buffer1, byte[] buffer2)
		{
			return Convert.ToBase64String(buffer1) == Convert.ToBase64String(buffer2);
		}

		bool CompareStringArrays(string[] left, string[] right)
		{
			string s1 = string.Join(" ", left);
			string s2 = string.Join(" ", right);
			return s1 == s2;
		}

		void Log(string message)
		{
			TestContext.WriteLine(message);
		}
	}
}
/*
 CurrentTestOutcome	InProgress	Microsoft.VisualStudio.TestTools.UnitTesting.UnitTestOutcome
 DataConnection	null	System.Data.Common.DbConnection
 DataRow	null	System.Data.DataRow
 DeploymentDirectory	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\Out"	string
 FullyQualifiedTestClassName	"Orthogonal.Common.Azure.UnitTests.TableDbTests"	string
 
 [0]	{[TestRunDirectory, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32]}	System.Collections.Generic.KeyValuePair<string,object>
 [1]	{[DeploymentDirectory, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\Out]}	System.Collections.Generic.KeyValuePair<string,object>
 [2]	{[ResultsDirectory, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\In]}	System.Collections.Generic.KeyValuePair<string,object>
 [3]	{[TestRunResultsDirectory, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\In\HERON]}	System.Collections.Generic.KeyValuePair<string,object>
 [4]	{[TestResultsDirectory, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\In]}	System.Collections.Generic.KeyValuePair<string,object>
 [5]	{[TestDir, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32]}	System.Collections.Generic.KeyValuePair<string,object>
 [6]	{[TestDeploymentDir, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\Out]}	System.Collections.Generic.KeyValuePair<string,object>
 [7]	{[TestLogsDir, K:\dev\Libraries\Orthogonal.Common\TestResults\Deploy_gregk 2019-03-30 10_22_32\In\HERON]}	System.Collections.Generic.KeyValuePair<string,object>
 [8]	{[FullyQualifiedTestClassName, Orthogonal.Common.Azure.UnitTests.TableDbTests]}	System.Collections.Generic.KeyValuePair<string,object>
 [9]	{[TestName, Method1]}	System.Collections.Generic.KeyValuePair<string,object>
 
 RequestedPage	null	System.Web.UI.Page
 ResultsDirectory	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\In"	string
 TestDeploymentDir	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\Out"	string
 TestDir	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32"	string
 TestLogsDir	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\In\\HERON"	string
 TestName	"Method1"	string
 TestResultsDirectory	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\In"	string
 TestRunDirectory	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32"	string
 TestRunResultsDirectory	"K:\\dev\\Libraries\\Orthogonal.Common\\TestResults\\Deploy_gregk 2019-03-30 10_22_32\\In\\HERON"	string
*/
