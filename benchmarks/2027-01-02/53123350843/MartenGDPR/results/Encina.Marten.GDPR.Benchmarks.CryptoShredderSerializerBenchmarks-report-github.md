```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    329.3 ns |     25.62 ns |   1.40 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    528.8 ns |     69.45 ns |   3.81 ns |  1.61 |    0.01 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 16,461.5 ns |  1,181.19 ns |  64.75 ns | 49.99 |    0.25 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 23,905.0 ns | 17,291.40 ns | 947.80 ns | 72.59 |    2.51 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  2,768.8 ns |    855.35 ns |  46.88 ns |  8.41 |    0.13 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,552.9 ns |  1,668.47 ns |  91.45 ns | 10.79 |    0.24 |    4 | 0.1335 |    2272 B |        8.88 |
