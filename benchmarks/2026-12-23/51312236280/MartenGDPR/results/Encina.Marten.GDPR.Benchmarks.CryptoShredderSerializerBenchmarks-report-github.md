```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    431.3 ns |    47.17 ns |  2.59 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    680.9 ns |    87.75 ns |  4.81 ns |  1.58 |    0.01 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 22,394.5 ns |   330.23 ns | 18.10 ns | 51.92 |    0.27 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 31,912.3 ns | 1,699.20 ns | 93.14 ns | 73.99 |    0.43 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  3,574.2 ns |   490.50 ns | 26.89 ns |  8.29 |    0.07 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,924.9 ns |   932.50 ns | 51.11 ns | 11.42 |    0.12 |    4 | 0.1297 |    2272 B |        8.88 |
