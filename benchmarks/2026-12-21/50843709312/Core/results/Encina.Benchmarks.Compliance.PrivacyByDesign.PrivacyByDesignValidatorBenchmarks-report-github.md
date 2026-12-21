```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 354.5 ns | 104.96 ns |  5.75 ns |  1.00 |    0.00 |    2 | 0.0067 |     560 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 701.0 ns | 174.74 ns |  9.58 ns |  1.98 |    0.04 |    3 | 0.0181 |    1568 B |        2.80 |
| &#39;Analyze: data minimization only&#39;               | 370.9 ns |  57.57 ns |  3.16 ns |  1.05 |    0.02 |    2 | 0.0105 |     896 B |        1.60 |
| &#39;Validate: default privacy inspection&#39;          | 161.4 ns |  34.57 ns |  1.90 ns |  0.46 |    0.01 |    1 | 0.0033 |     280 B |        0.50 |
| &#39;Analyze: large field count (15 properties)&#39;    | 820.5 ns | 213.23 ns | 11.69 ns |  2.31 |    0.04 |    3 | 0.0267 |    2264 B |        4.04 |
