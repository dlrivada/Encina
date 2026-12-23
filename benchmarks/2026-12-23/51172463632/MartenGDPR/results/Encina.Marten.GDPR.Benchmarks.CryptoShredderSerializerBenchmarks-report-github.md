```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    488.5 ns | 1,081.80 ns |  59.30 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    623.2 ns |     9.51 ns |   0.52 ns |  1.29 |    0.15 |    1 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 22,437.2 ns | 1,572.66 ns |  86.20 ns | 46.42 |    5.25 |    4 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,409.5 ns | 5,407.95 ns | 296.43 ns | 64.98 |    7.36 |    5 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,346.1 ns |   565.22 ns |  30.98 ns |  6.92 |    0.78 |    2 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,889.6 ns |   149.62 ns |   8.20 ns | 10.12 |    1.14 |    3 | 0.1297 |    2272 B |        8.88 |
