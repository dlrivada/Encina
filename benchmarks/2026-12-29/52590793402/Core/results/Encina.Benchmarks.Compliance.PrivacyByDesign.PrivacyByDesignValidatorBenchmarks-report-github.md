```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 507.5 ns | 139.78 ns |  7.66 ns |  1.00 |    0.00 |    3 | 0.0401 |      - |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 904.6 ns | 580.37 ns | 31.81 ns |  1.78 |    0.06 |    4 | 0.1001 | 0.0010 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 369.5 ns |  67.58 ns |  3.70 ns |  0.73 |    0.01 |    2 | 0.0534 |      - |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 194.8 ns |  37.72 ns |  2.07 ns |  0.38 |    0.01 |    1 | 0.0167 |      - |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 893.7 ns | 123.89 ns |  6.79 ns |  1.76 |    0.03 |    4 | 0.1345 | 0.0019 |    2264 B |        3.37 |
