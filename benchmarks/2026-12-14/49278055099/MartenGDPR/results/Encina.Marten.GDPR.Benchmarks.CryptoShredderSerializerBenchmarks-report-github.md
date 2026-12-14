```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    357.1 ns |  22.61 ns |  1.24 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    636.2 ns |  37.04 ns |  2.03 ns |  1.78 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 17,921.5 ns | 556.17 ns | 30.49 ns | 50.18 |    0.17 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 21,239.5 ns | 764.40 ns | 41.90 ns | 59.47 |    0.21 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,426.7 ns | 292.27 ns | 16.02 ns |  9.60 |    0.05 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,542.3 ns | 122.24 ns |  6.70 ns |  9.92 |    0.03 |    3 | 0.0267 |    2272 B |        8.88 |
