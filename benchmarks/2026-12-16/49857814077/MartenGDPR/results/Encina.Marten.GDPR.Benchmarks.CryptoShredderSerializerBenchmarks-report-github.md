```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    345.5 ns |    103.12 ns |   5.65 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    644.9 ns |     62.44 ns |   3.42 ns |  1.87 |    0.03 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 19,024.1 ns |  7,556.19 ns | 414.18 ns | 55.08 |    1.29 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 20,251.9 ns | 12,596.27 ns | 690.44 ns | 58.63 |    1.92 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,331.4 ns |    872.54 ns |  47.83 ns |  9.64 |    0.18 |    3 | 0.0420 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,461.7 ns |  1,649.21 ns |  90.40 ns | 10.02 |    0.27 |    3 | 0.0267 |    2272 B |        8.88 |
