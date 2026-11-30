```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.94 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    651.3 ns |  59.09 ns |  3.24 ns |  1.00 |    0.00 |    1 | 0.0095 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |  1,054.4 ns |  46.30 ns |  2.54 ns |  1.62 |    0.01 |    2 | 0.0362 |     944 B |        3.69 |
| CryptoDeserializer_NestedPiiEvent | 31,429.6 ns | 613.98 ns | 33.65 ns | 48.26 |    0.21 |    5 | 0.3662 |   10304 B |       40.25 |
| CryptoSerializer_NestedPiiEvent   | 38,032.8 ns | 111.73 ns |  6.12 ns | 58.39 |    0.25 |    6 | 0.4272 |   11304 B |       44.16 |
| CryptoSerializer_NonPiiNested     |  5,672.9 ns | 882.45 ns | 48.37 ns |  8.71 |    0.07 |    3 | 0.1450 |    3656 B |       14.28 |
| CryptoSerializer_PiiEvent         |  7,024.3 ns | 182.92 ns | 10.03 ns | 10.78 |    0.05 |    4 | 0.0839 |    2288 B |        8.94 |
