```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    482.6 ns |   169.37 ns |   9.28 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    764.6 ns |    22.09 ns |   1.21 ns |  1.58 |    0.03 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 25,990.0 ns | 3,043.04 ns | 166.80 ns | 53.86 |    0.94 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 30,411.5 ns |   699.73 ns |  38.35 ns | 63.03 |    1.04 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,378.6 ns |   224.24 ns |  12.29 ns |  9.07 |    0.15 |    3 | 0.0381 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,911.6 ns | 1,735.37 ns |  95.12 ns | 10.18 |    0.24 |    3 | 0.0229 |    2272 B |        8.88 |
