```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    395.1 ns |    93.88 ns |   5.15 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    549.2 ns |    80.94 ns |   4.44 ns |  1.39 |    0.02 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 16,908.3 ns | 1,242.79 ns |  68.12 ns | 42.80 |    0.50 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 23,528.5 ns | 7,544.82 ns | 413.56 ns | 59.55 |    1.13 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  2,731.8 ns | 1,609.02 ns |  88.20 ns |  6.91 |    0.21 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,635.8 ns |   506.57 ns |  27.77 ns |  9.20 |    0.12 |    4 | 0.1297 |    2272 B |        8.88 |
