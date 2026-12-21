```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    360.1 ns |    454.9 ns |  24.93 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    641.1 ns |    370.9 ns |  20.33 ns |  1.79 |    0.12 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 17,567.9 ns | 12,775.8 ns | 700.28 ns | 48.96 |    3.50 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 19,777.1 ns |    909.0 ns |  49.83 ns | 55.11 |    3.44 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,332.7 ns |    525.0 ns |  28.78 ns |  9.29 |    0.58 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,306.5 ns |    367.2 ns |  20.13 ns |  9.21 |    0.58 |    3 | 0.0267 |    2272 B |        8.88 |
