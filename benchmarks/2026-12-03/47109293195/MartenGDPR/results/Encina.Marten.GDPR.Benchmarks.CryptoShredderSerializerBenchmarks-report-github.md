```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    471.7 ns |    33.98 ns |   1.86 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    755.1 ns |    63.78 ns |   3.50 ns |  1.60 |    0.01 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 27,599.7 ns | 1,004.36 ns |  55.05 ns | 58.52 |    0.22 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,042.0 ns | 3,204.37 ns | 175.64 ns | 65.81 |    0.39 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,372.7 ns |    60.33 ns |   3.31 ns |  9.27 |    0.03 |    3 | 0.0381 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,964.9 ns |   254.36 ns |  13.94 ns | 10.53 |    0.04 |    3 | 0.0229 |    2272 B |        8.88 |
