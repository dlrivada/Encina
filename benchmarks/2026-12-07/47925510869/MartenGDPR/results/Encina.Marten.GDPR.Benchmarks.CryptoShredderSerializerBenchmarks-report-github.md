```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    551.6 ns |    45.79 ns |   2.51 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    875.1 ns |    64.91 ns |   3.56 ns |  1.59 |    0.01 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 27,462.5 ns | 1,087.82 ns |  59.63 ns | 49.79 |    0.22 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 39,496.5 ns | 3,272.87 ns | 179.40 ns | 71.61 |    0.40 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,554.0 ns | 2,146.85 ns | 117.68 ns |  8.26 |    0.19 |    3 | 0.2136 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,170.4 ns |   256.64 ns |  14.07 ns | 11.19 |    0.05 |    4 | 0.1297 |    2272 B |        8.88 |
