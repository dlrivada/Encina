```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 436.0 ns |  49.93 ns |  2.74 ns |  1.00 |    0.00 |    3 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 766.2 ns |  61.10 ns |  3.35 ns |  1.76 |    0.01 |    4 | 0.0200 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 360.0 ns |  93.01 ns |  5.10 ns |  0.83 |    0.01 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 164.1 ns |  12.17 ns |  0.67 ns |  0.38 |    0.00 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 890.4 ns | 820.38 ns | 44.97 ns |  2.04 |    0.09 |    4 | 0.0267 |    2264 B |        3.37 |
