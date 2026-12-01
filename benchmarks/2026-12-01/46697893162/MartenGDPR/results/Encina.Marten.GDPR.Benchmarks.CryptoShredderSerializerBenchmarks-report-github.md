```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    582.7 ns |    49.53 ns |   2.71 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    884.8 ns |    66.75 ns |   3.66 ns |  1.52 |    0.01 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 31,594.7 ns |   963.04 ns |  52.79 ns | 54.22 |    0.23 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 38,074.1 ns | 6,295.46 ns | 345.08 ns | 65.34 |    0.58 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,721.7 ns |   322.99 ns |  17.70 ns |  8.10 |    0.04 |    3 | 0.2136 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,289.9 ns |   663.53 ns |  36.37 ns | 10.79 |    0.07 |    4 | 0.1297 |    2272 B |        8.88 |
