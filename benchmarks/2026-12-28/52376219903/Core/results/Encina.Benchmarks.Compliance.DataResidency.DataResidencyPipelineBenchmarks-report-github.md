```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 14.712 μs |  5.621 μs | 0.3081 μs |  1.00 |    0.00 |    2 | 1.1749 | 0.2289 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 14.736 μs |  4.573 μs | 0.2506 μs |  1.00 |    0.02 |    2 | 1.2207 | 0.2136 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 14.609 μs | 11.053 μs | 0.6059 μs |  0.99 |    0.04 |    2 | 1.2207 | 0.1984 |  20.11 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     |  9.123 μs |  7.870 μs | 0.4314 μs |  0.62 |    0.03 |    1 | 1.0681 | 0.0305 |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        |  9.225 μs |  1.144 μs | 0.0627 μs |  0.63 |    0.01 |    1 | 1.0681 | 0.0305 |  17.61 KB |        0.91 |
