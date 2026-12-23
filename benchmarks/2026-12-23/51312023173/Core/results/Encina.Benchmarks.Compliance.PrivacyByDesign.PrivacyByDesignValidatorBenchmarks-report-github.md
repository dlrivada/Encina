```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|--------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 426.3 ns |  18.26 ns | 1.00 ns |  1.00 |    0.00 |    2 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 811.0 ns | 109.14 ns | 5.98 ns |  1.90 |    0.01 |    3 | 0.0200 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 370.2 ns |   5.11 ns | 0.28 ns |  0.87 |    0.00 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 168.6 ns |   5.00 ns | 0.27 ns |  0.40 |    0.00 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 882.3 ns | 164.68 ns | 9.03 ns |  2.07 |    0.02 |    3 | 0.0267 |    2264 B |        3.37 |
