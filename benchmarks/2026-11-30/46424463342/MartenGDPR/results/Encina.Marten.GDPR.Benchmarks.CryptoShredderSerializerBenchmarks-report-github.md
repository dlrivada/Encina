```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    356.2 ns |   144.89 ns |   7.94 ns |  1.00 |    0.03 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    564.1 ns |    73.47 ns |   4.03 ns |  1.58 |    0.03 |    2 | 0.0563 |     944 B |        3.69 |
| CryptoDeserializer_NestedPiiEvent | 17,630.7 ns | 9,471.54 ns | 519.17 ns | 49.51 |    1.58 |    5 | 0.6104 |   10304 B |       40.25 |
| CryptoSerializer_NestedPiiEvent   | 23,445.8 ns |   734.69 ns |  40.27 ns | 65.84 |    1.26 |    6 | 0.6714 |   11304 B |       44.16 |
| CryptoSerializer_NonPiiNested     |  2,944.8 ns | 1,653.22 ns |  90.62 ns |  8.27 |    0.27 |    3 | 0.2174 |    3656 B |       14.28 |
| CryptoSerializer_PiiEvent         |  3,672.9 ns | 1,552.79 ns |  85.11 ns | 10.31 |    0.29 |    4 | 0.1335 |    2288 B |        8.94 |
