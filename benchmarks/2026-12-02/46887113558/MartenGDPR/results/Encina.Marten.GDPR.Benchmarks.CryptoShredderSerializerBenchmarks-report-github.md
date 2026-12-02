```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    478.5 ns |   144.30 ns |   7.91 ns |  1.00 |    0.00 |    1 | 0.0029 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    767.1 ns |    52.86 ns |   2.90 ns |  1.60 |    0.02 |    2 | 0.0105 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 25,938.6 ns | 6,648.91 ns | 364.45 ns | 54.22 |    1.02 |    4 | 0.1221 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 30,488.8 ns | 2,079.55 ns | 113.99 ns | 63.73 |    0.93 |    4 | 0.1221 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  4,354.0 ns |   355.48 ns |  19.49 ns |  9.10 |    0.13 |    3 | 0.0381 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  4,974.4 ns |   306.45 ns |  16.80 ns | 10.40 |    0.15 |    3 | 0.0229 |    2272 B |        8.88 |
