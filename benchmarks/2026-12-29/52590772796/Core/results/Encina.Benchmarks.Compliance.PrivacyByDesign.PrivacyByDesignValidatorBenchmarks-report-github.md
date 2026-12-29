```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|--------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 426.8 ns | 172.10 ns | 9.43 ns |  1.00 |    0.00 |    3 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 778.7 ns |  66.17 ns | 3.63 ns |  1.83 |    0.04 |    4 | 0.0200 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 348.9 ns |  75.37 ns | 4.13 ns |  0.82 |    0.02 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 167.0 ns |  18.10 ns | 0.99 ns |  0.39 |    0.01 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 825.8 ns | 108.16 ns | 5.93 ns |  1.94 |    0.04 |    4 | 0.0267 |    2264 B |        3.37 |
