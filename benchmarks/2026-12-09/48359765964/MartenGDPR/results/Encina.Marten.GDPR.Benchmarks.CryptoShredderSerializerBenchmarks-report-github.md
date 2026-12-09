```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    355.1 ns |  12.73 ns |  0.70 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    649.3 ns |  57.01 ns |  3.12 ns |  1.83 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 18,059.2 ns | 592.24 ns | 32.46 ns | 50.86 |    0.12 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 20,917.4 ns | 397.36 ns | 21.78 ns | 58.91 |    0.11 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,445.5 ns |  59.47 ns |  3.26 ns |  9.70 |    0.02 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,546.5 ns |  26.18 ns |  1.43 ns |  9.99 |    0.02 |    3 | 0.0267 |    2272 B |        8.88 |
