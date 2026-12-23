```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    640.1 ns |    41.90 ns |  2.30 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    920.3 ns |     7.58 ns |  0.42 ns |  1.44 |    0.00 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 30,780.1 ns | 1,783.77 ns | 97.77 ns | 48.09 |    0.20 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 36,900.8 ns | 1,000.32 ns | 54.83 ns | 57.65 |    0.19 |    5 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,820.2 ns |   427.13 ns | 23.41 ns |  7.53 |    0.04 |    3 | 0.2136 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,286.6 ns |   389.61 ns | 21.36 ns |  9.82 |    0.04 |    4 | 0.1297 |    2272 B |        8.88 |
