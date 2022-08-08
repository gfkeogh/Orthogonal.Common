using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class MathTests : FixtureBase
	{
		[TestMethod]
		[TestCategory("Slow")]
		[Ignore]
		public void T010_BigIntegerFactor()
		{
			var rand = new Random();
			var watch = new Stopwatch();
			// This many loops and the size of 'n' should take around 10 seconds
			for (int i =0; i < 20; i++)
			{
				int n1 = rand.Next();
				int n2 = rand.Next();
				long n = ((long)n1 << 21) ^ n2;
				watch.Restart();
				var factors = MathUtils.FactorNaive(n).ToArray();
				double secs = watch.Elapsed.TotalSeconds;
				if (factors.Length == 1)
				{
					Trace($"{secs,5:F2} {n,20} = \u2588");
				}
				else
				{
					string join = string.Join(" \u2022 ", factors);
					Trace($"{secs,5:F2} {n,20} = {join}");
				}
			}
		}

		[TestMethod]
		public void T020_IsProbablePrime()
		{
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(2, 1, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(2, 0, 1));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(3, 1, 0));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(4, 1, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(1811, 2, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(1811, 0, 2));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(7837703, 3, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(7837703, 0, 3));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(291370089579353, 4, 0));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(291370089579353, 0, 4));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(39050914713252121, 5, 0));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(39050914713252121, 0, 5));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("155393445595656594577"), 0, 6));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("155393445595656594577"), 6, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("390181308433170467935083882943"), 0, 10));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("390181308433170467935083882943"), 10, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("170141183460469231731687303715884105727"), 0, 10));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("170141183460469231731687303715884105727"), 10, 0));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("475420437734698220747368027166749382927701417016557193662268716376935476241"), 0, 10));
			Assert.IsTrue(MathUtils.IsMillerRabinPrime(BigInteger.Parse("475420437734698220747368027166749382927701417016557193662268716376935476241"), 10, 0));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(BigInteger.Parse("7000512345531777442390502298217801758199781202279455132536738359808511"), 0, 10));
			Assert.IsFalse(MathUtils.IsMillerRabinPrime(BigInteger.Parse("7000512345531777442390502298217801758199781202279455132536738359808511"), 10, 0));
			using (var rsa = new RSACryptoServiceProvider(384))
			{
				var p = rsa.ExportParameters(true);
				var bigP = BigFromBytes(p.P);
				var bigQ = BigFromBytes(p.Q);
				var bigM = BigFromBytes(p.Modulus);
				var bigDP = BigFromBytes(p.DP);
				var bigDQ = BigFromBytes(p.DQ);
				var bigInverseQ = BigFromBytes(p.InverseQ);
				Trace("P ............... {0,5} {1}", MathUtils.IsMillerRabinPrime(bigP, 10, 0), bigP);
				Trace("Q ............... {0,5} {1}", MathUtils.IsMillerRabinPrime(bigQ, 10, 0), bigQ);
				Trace("Modulus ......... {0,5} {1}", MathUtils.IsMillerRabinPrime(bigM, 10, 0), bigM);
				Trace("DP .............. {0,5} {1}", MathUtils.IsMillerRabinPrime(bigDP, 10, 0), bigDP);
				Trace("DQ .............. {0,5} {1}", MathUtils.IsMillerRabinPrime(bigDQ, 10, 0), bigDQ);
				Trace("InverseQ ........ {0,5} {1}", MathUtils.IsMillerRabinPrime(bigInverseQ, 10, 0), bigInverseQ);
			}
		}
		[TestMethod]
		public void T030_PollardRho()
		{
			var callback = new Action<RhoCallbackReason,int,BigInteger>((r, i, n) =>
			{
				if (i == 0 || i % 100000 == 0)
				{
					Trace("{0} {1} {2}", r, i, n);
				}
			});
			Factdump(2, callback);
			Factdump(3, callback);
			Factdump(4, callback);
			Factdump(1003, callback);
			Factdump(7837703, callback);
			Factdump(BigInteger.Parse("246850934195423"), callback);
			Factdump(BigInteger.Parse("206498606350531335238421"), callback);
			// UNCOMMENT THE FOLLOWING LINES IF YOU DON'T MIND WAITING
			//Trace("Working on a 33 digit number - Wait about a minute or so...");
			//Factdump(BigInteger.Parse("357567578922461192142765522716897"));
		}

		[TestMethod]
		public void T040_MakePrimes()
		{
			const int PrimeDigits = 50;
			const int PrimeCount = 20;
			const string Digits = "1379245680";
			var rand = new Random();
			var primes = new List<BigInteger>();
			Trace("Generating {0} {1}-digit probable primes", PrimeCount, PrimeDigits);
			while (primes.Count < PrimeCount)
			{
				string s = Digits[rand.Next(0, 9)] +
					new string(Enumerable.Range(0, PrimeDigits - 2).Select(n => Digits[rand.Next(0, 10)]).ToArray()) +
					Digits[rand.Next(0, 4)];
				var bi = BigInteger.Parse(s);
				if (MathUtils.IsMillerRabinPrime(bi, 5, 5))
				{
					Trace("{0}", bi);
					primes.Add(bi);
				}
			}
			var p1 = primes[rand.Next(0, primes.Count)];
			var p2 = primes[rand.Next(0, primes.Count)];
			var biprod = p1 * p2;
			Trace("\n{0} x {1} =\n{2} (Prime = {3})", p1, p2, biprod, MathUtils.IsMillerRabinPrime(biprod, 5, 5));
		}

		void Factdump(BigInteger n, Action<RhoCallbackReason, int, BigInteger> callback)
		{
			var factors = MathUtils.PollardRhoFactor(n, callback);
			if (factors.Length == 1)
			{
				Trace("\u2588 {0} = PRIME", n);
			}
			else
			{
				Trace("\u2588 {0} = {1}", n, string.Join(" \xd7 ", factors.Select(f => f.ToString())));
			}
		}

		BigInteger BigFromBytes(byte[] buffer)
		{
			return new BigInteger(buffer.Reverse().Concat(new byte[] { 0x00 }).ToArray());
		}
	}
}
