```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.088 μs | 0.8066 μs | 0.0442 μs |  1.00 |    0.00 |    3 | 0.0114 | 0.0076 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.132 μs | 0.1105 μs | 0.0061 μs |  0.54 |    0.01 |    1 | 0.0057 | 0.0038 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.772 μs | 0.3212 μs | 0.0176 μs |  0.85 |    0.02 |    3 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.369 μs | 0.3687 μs | 0.0202 μs |  0.66 |    0.01 |    2 | 0.0076 | 0.0057 |     648 B |        0.53 |
