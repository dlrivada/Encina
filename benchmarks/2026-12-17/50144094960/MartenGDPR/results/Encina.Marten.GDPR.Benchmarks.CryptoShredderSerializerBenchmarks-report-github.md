```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    423.5 ns |    53.05 ns |   2.91 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    666.9 ns |   134.35 ns |   7.36 ns |  1.57 |    0.02 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 20,926.6 ns | 1,989.72 ns | 109.06 ns | 49.42 |    0.37 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,638.6 ns | 7,153.00 ns | 392.08 ns | 74.71 |    0.92 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,594.2 ns |   241.83 ns |  13.26 ns |  8.49 |    0.06 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,811.9 ns |   520.33 ns |  28.52 ns | 11.36 |    0.09 |    4 | 0.1297 |    2272 B |        8.88 |
