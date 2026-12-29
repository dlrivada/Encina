```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 20.10 μs |  6.356 μs | 0.348 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0305 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 21.52 μs | 30.017 μs | 1.645 μs |  1.07 |    0.07 |    2 | 0.2441 | 0.0610 |  19.95 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 20.38 μs |  4.727 μs | 0.259 μs |  1.01 |    0.02 |    2 | 0.2441 | 0.0610 |   20.1 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 11.47 μs |  2.469 μs | 0.135 μs |  0.57 |    0.01 |    1 | 0.2136 |      - |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 11.65 μs |  0.866 μs | 0.047 μs |  0.58 |    0.01 |    1 | 0.2136 |      - |  17.61 KB |        0.91 |
