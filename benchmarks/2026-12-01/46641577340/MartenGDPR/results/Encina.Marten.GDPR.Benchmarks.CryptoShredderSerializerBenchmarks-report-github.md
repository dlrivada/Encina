```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    493.9 ns |    51.76 ns |   2.84 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    777.0 ns |   109.70 ns |   6.01 ns |  1.57 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 28,535.9 ns |   376.41 ns |  20.63 ns | 57.78 |    0.29 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 33,177.6 ns | 4,363.09 ns | 239.16 ns | 67.18 |    0.54 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,505.1 ns |   318.28 ns |  17.45 ns |  9.12 |    0.05 |    3 | 0.0381 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  5,182.0 ns |   665.72 ns |  36.49 ns | 10.49 |    0.08 |    3 | 0.0229 |    2272 B |        8.88 |
