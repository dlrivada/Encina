```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,197.8 ns | 1,860.2 ns | 101.96 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,111.5 ns |   612.7 ns |  33.59 ns |  0.93 |    0.08 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              |   980.4 ns |   787.6 ns |  43.17 ns |  0.82 |    0.07 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            |   999.0 ns |   199.1 ns |  10.91 ns |  0.84 |    0.07 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   954.4 ns |   833.9 ns |  45.71 ns |  0.80 |    0.07 |    1 | 0.0038 | 0.0029 |     400 B |        1.14 |
