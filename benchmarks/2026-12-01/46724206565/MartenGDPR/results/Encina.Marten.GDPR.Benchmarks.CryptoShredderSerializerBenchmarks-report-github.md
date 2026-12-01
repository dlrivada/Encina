```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.62 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    356.0 ns |   3.60 ns |  0.20 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    618.4 ns |  82.01 ns |  4.50 ns |  1.74 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 17,427.4 ns | 615.91 ns | 33.76 ns | 48.95 |    0.09 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 21,815.2 ns | 375.98 ns | 20.61 ns | 61.27 |    0.06 |    5 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,436.8 ns | 172.21 ns |  9.44 ns |  9.65 |    0.02 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,514.4 ns | 271.64 ns | 14.89 ns |  9.87 |    0.04 |    3 | 0.0267 |    2272 B |        8.88 |
