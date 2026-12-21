```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,309.2 ns | 172.6 ns |  9.46 ns |  1.00 |    0.00 |    1 | 0.0134 | 0.0114 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,283.4 ns | 258.9 ns | 14.19 ns |  0.98 |    0.01 |    1 | 0.0153 | 0.0134 |     424 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              | 1,166.3 ns | 231.3 ns | 12.68 ns |  0.89 |    0.01 |    1 | 0.0153 | 0.0134 |     424 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            | 1,167.7 ns | 195.6 ns | 10.72 ns |  0.89 |    0.01 |    1 | 0.0153 | 0.0134 |     424 B |        1.20 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   992.3 ns | 573.0 ns | 31.41 ns |  0.76 |    0.02 |    1 | 0.0153 | 0.0134 |     384 B |        1.09 |
