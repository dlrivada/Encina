```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.62 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                            | Mean        | Error     | StdDev      | Median      | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|------------:|------------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    442.8 ns |  16.60 ns |    24.33 ns |    454.6 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    669.1 ns |   3.58 ns |     5.25 ns |    669.1 ns |  1.52 |    0.08 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 21,550.1 ns | 598.80 ns |   839.43 ns | 20,815.7 ns | 48.81 |    3.24 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,134.6 ns | 927.62 ns | 1,330.37 ns | 31,354.3 ns | 70.51 |    4.84 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,588.0 ns |  32.53 ns |    47.69 ns |  3,575.3 ns |  8.13 |    0.45 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,731.8 ns |  23.26 ns |    32.61 ns |  4,731.8 ns | 10.72 |    0.59 |    4 | 0.1297 |    2272 B |        8.88 |
