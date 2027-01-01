```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.42GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 13.869 μs | 5.3325 μs | 0.2923 μs |  1.00 |    0.00 |    2 | 1.1749 | 0.2289 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 13.908 μs | 1.3765 μs | 0.0755 μs |  1.00 |    0.02 |    2 | 1.2207 | 0.2136 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 13.728 μs | 1.4971 μs | 0.0821 μs |  0.99 |    0.02 |    2 | 1.2207 | 0.1984 |  20.11 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     |  8.855 μs | 0.6897 μs | 0.0378 μs |  0.64 |    0.01 |    1 | 1.0681 | 0.0305 |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        |  8.637 μs | 0.4926 μs | 0.0270 μs |  0.62 |    0.01 |    1 | 1.0681 | 0.0305 |  17.61 KB |        0.91 |
