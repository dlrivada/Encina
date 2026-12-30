```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   |  6.497 μs | 4.2077 μs | 0.2306 μs |  1.00 |    0.00 |    2 | 0.0381 | 0.0305 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 10.059 μs | 6.4177 μs | 0.3518 μs |  1.55 |    0.07 |    3 | 0.0610 | 0.0458 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            |  8.901 μs | 5.6220 μs | 0.3082 μs |  1.37 |    0.06 |    3 | 0.0458 | 0.0305 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      |  2.822 μs | 0.0723 μs | 0.0040 μs |  0.43 |    0.01 |    1 | 0.0305 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         |  2.712 μs | 0.0933 μs | 0.0051 μs |  0.42 |    0.01 |    1 | 0.0305 |      - |   2.64 KB |        0.74 |
