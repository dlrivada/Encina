```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 22.93 μs |  2.801 μs | 0.154 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0305 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 23.52 μs | 12.153 μs | 0.666 μs |  1.03 |    0.03 |    2 | 0.2441 | 0.0610 |  19.95 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 21.26 μs |  2.122 μs | 0.116 μs |  0.93 |    0.01 |    2 | 0.2441 | 0.0610 |   20.1 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 13.28 μs |  2.643 μs | 0.145 μs |  0.58 |    0.01 |    1 | 0.2136 |      - |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 12.74 μs |  1.355 μs | 0.074 μs |  0.56 |    0.00 |    1 | 0.2136 |      - |  17.61 KB |        0.91 |
