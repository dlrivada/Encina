```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 459.8 ns | 297.94 ns | 16.33 ns |  1.00 |    0.00 |    3 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 783.9 ns |  42.07 ns |  2.31 ns |  1.71 |    0.05 |    4 | 0.0200 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 366.2 ns |  60.26 ns |  3.30 ns |  0.80 |    0.03 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 169.4 ns |  94.02 ns |  5.15 ns |  0.37 |    0.01 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 904.4 ns | 715.61 ns | 39.23 ns |  1.97 |    0.10 |    4 | 0.0267 |    2264 B |        3.37 |
