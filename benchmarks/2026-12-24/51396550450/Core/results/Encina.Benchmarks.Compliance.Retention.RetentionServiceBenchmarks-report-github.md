```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.157 μs | 0.1178 μs | 0.0065 μs |  1.00 |    2 | 0.0114 | 0.0076 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.179 μs | 0.2308 μs | 0.0127 μs |  0.55 |    1 | 0.0057 | 0.0038 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.815 μs | 0.1942 μs | 0.0106 μs |  0.84 |    2 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.404 μs | 0.5909 μs | 0.0324 μs |  0.65 |    1 | 0.0076 | 0.0057 |     648 B |        0.53 |
