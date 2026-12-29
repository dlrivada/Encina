```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.092 μs | 0.3749 μs | 0.0205 μs |  1.00 |    4 | 0.0114 | 0.0076 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.130 μs | 0.2725 μs | 0.0149 μs |  0.54 |    1 | 0.0057 | 0.0038 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.729 μs | 0.2146 μs | 0.0118 μs |  0.83 |    3 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.377 μs | 0.2918 μs | 0.0160 μs |  0.66 |    2 | 0.0076 | 0.0057 |     648 B |        0.53 |
