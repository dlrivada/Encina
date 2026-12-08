```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    582.2 ns |   133.94 ns |  7.34 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    878.8 ns |    47.71 ns |  2.62 ns |  1.51 |    0.02 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 29,258.2 ns | 1,758.92 ns | 96.41 ns | 50.26 |    0.56 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 37,159.2 ns | 1,144.50 ns | 62.73 ns | 63.84 |    0.70 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,768.6 ns |   457.28 ns | 25.07 ns |  8.19 |    0.10 |    3 | 0.2136 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,248.0 ns | 1,128.66 ns | 61.87 ns | 10.73 |    0.15 |    4 | 0.1297 |    2272 B |        8.88 |
