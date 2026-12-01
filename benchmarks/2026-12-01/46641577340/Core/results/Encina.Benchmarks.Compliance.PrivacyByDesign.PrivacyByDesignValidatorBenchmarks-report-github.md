```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 454.2 ns | 127.40 ns |  6.98 ns |  1.00 |    0.00 |    2 | 0.0067 |     560 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 932.8 ns |  67.02 ns |  3.67 ns |  2.05 |    0.03 |    3 | 0.0181 |    1568 B |        2.80 |
| &#39;Analyze: data minimization only&#39;               | 414.1 ns |  52.40 ns |  2.87 ns |  0.91 |    0.01 |    2 | 0.0105 |     896 B |        1.60 |
| &#39;Validate: default privacy inspection&#39;          | 180.2 ns |  14.93 ns |  0.82 ns |  0.40 |    0.01 |    1 | 0.0033 |     280 B |        0.50 |
| &#39;Analyze: large field count (15 properties)&#39;    | 888.4 ns | 320.83 ns | 17.59 ns |  1.96 |    0.04 |    3 | 0.0267 |    2264 B |        4.04 |
