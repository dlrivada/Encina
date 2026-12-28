```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    483.3 ns |  59.52 ns |  3.26 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    766.5 ns | 118.58 ns |  6.50 ns |  1.59 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 25,631.4 ns | 969.52 ns | 53.14 ns | 53.03 |    0.32 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,125.4 ns | 399.70 ns | 21.91 ns | 64.40 |    0.38 |    5 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,361.1 ns | 461.19 ns | 25.28 ns |  9.02 |    0.07 |    3 | 0.0381 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,883.4 ns | 361.92 ns | 19.84 ns | 10.10 |    0.07 |    3 | 0.0229 |    2272 B |        8.88 |
