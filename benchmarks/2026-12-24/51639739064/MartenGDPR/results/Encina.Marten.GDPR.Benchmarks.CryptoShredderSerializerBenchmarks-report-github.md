```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    577.6 ns |   251.46 ns |  13.78 ns |  1.00 |    0.00 |    1 | 0.0095 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    888.9 ns |    86.59 ns |   4.75 ns |  1.54 |    0.03 |    2 | 0.0372 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 31,853.4 ns | 2,246.48 ns | 123.14 ns | 55.17 |    1.15 |    5 | 0.3662 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 36,898.9 ns | 5,628.66 ns | 308.53 ns | 63.90 |    1.39 |    5 | 0.4272 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,937.7 ns |   153.33 ns |   8.40 ns |  8.55 |    0.18 |    3 | 0.1450 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,670.5 ns |   348.76 ns |  19.12 ns | 11.55 |    0.24 |    4 | 0.0839 |    2272 B |        8.88 |
