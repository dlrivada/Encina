```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error    | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|---------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 30.92 μs | 3.608 μs | 0.198 μs |  1.00 |    2 | 0.7324 | 0.1221 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 32.11 μs | 3.252 μs | 0.178 μs |  1.04 |    2 | 0.7935 | 0.1221 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 32.24 μs | 4.890 μs | 0.268 μs |  1.04 |    2 | 0.7935 | 0.1221 |   20.1 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 20.69 μs | 1.220 μs | 0.067 μs |  0.67 |    1 | 0.7019 |      - |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 20.44 μs | 0.723 μs | 0.040 μs |  0.66 |    1 | 0.7019 |      - |  17.61 KB |        0.91 |
