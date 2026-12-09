```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|-----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    605.5 ns |   104.6 ns |  5.73 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    927.6 ns |   100.4 ns |  5.50 ns |  1.53 |    0.01 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 29,262.2 ns | 1,116.6 ns | 61.20 ns | 48.33 |    0.40 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 37,467.5 ns | 1,618.5 ns | 88.72 ns | 61.88 |    0.52 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  5,067.2 ns |   516.0 ns | 28.28 ns |  8.37 |    0.08 |    3 | 0.2136 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  6,222.1 ns |   276.1 ns | 15.14 ns | 10.28 |    0.09 |    4 | 0.1297 |    2272 B |        8.88 |
