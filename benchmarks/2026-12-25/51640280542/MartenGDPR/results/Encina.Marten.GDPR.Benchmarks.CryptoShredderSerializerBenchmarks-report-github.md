```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| InnerSerializer_NonPii            |    316.8 ns |    26.03 ns |   1.43 ns |  1.00 |    0.00 |    1 | 0.0153 |     256 B |        1.00 |
| CryptoSerializer_NonPii           |    488.6 ns |   151.85 ns |   8.32 ns |  1.54 |    0.02 |    2 | 0.0553 |     936 B |        3.66 |
| CryptoDeserializer_NestedPiiEvent | 15,508.6 ns | 2,109.03 ns | 115.60 ns | 48.95 |    0.37 |    5 | 0.6104 |   10272 B |       40.12 |
| CryptoSerializer_NestedPiiEvent   | 21,988.2 ns | 2,918.17 ns | 159.95 ns | 69.41 |    0.51 |    6 | 0.6714 |   11280 B |       44.06 |
| CryptoSerializer_NonPiiNested     |  2,558.3 ns | 1,199.28 ns |  65.74 ns |  8.08 |    0.18 |    3 | 0.2174 |    3648 B |       14.25 |
| CryptoSerializer_PiiEvent         |  3,328.4 ns |   584.10 ns |  32.02 ns | 10.51 |    0.10 |    4 | 0.1335 |    2272 B |        8.88 |
