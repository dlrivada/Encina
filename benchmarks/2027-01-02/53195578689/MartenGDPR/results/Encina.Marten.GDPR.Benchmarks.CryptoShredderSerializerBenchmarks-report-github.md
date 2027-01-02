```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    355.4 ns |    17.34 ns |  0.95 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    627.0 ns |    57.88 ns |  3.17 ns |  1.76 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 17,850.5 ns | 1,142.46 ns | 62.62 ns | 50.23 |    0.19 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 21,044.4 ns | 1,156.91 ns | 63.41 ns | 59.22 |    0.21 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,371.6 ns |    56.93 ns |  3.12 ns |  9.49 |    0.02 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,473.1 ns |    32.55 ns |  1.78 ns |  9.77 |    0.02 |    3 | 0.0267 |    2272 B |        8.88 |
