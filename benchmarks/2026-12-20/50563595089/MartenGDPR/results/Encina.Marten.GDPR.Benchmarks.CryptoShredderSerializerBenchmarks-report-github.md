```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                            | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|----------:|------------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    425.5 ns |   1.68 ns |   2.46 ns |    425.6 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    677.9 ns |   6.06 ns |   8.68 ns |    674.5 ns |  1.59 |    0.02 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 23,465.6 ns | 272.63 ns | 399.61 ns | 23,654.6 ns | 55.15 |    0.98 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 30,817.2 ns | 632.01 ns | 926.39 ns | 31,492.8 ns | 72.43 |    2.18 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,522.9 ns |  19.14 ns |  27.45 ns |  3,518.5 ns |  8.28 |    0.08 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,885.1 ns |  52.37 ns |  73.41 ns |  4,922.5 ns | 11.48 |    0.18 |    4 | 0.1297 |    2272 B |        8.88 |
