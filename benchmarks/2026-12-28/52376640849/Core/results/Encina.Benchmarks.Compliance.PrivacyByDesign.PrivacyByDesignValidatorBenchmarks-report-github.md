```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|--------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 389.0 ns |  83.73 ns | 4.59 ns |  1.00 |    0.00 |    3 | 0.0401 |      - |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 696.3 ns | 131.76 ns | 7.22 ns |  1.79 |    0.02 |    4 | 0.1001 | 0.0010 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 285.3 ns | 130.05 ns | 7.13 ns |  0.73 |    0.02 |    2 | 0.0534 |      - |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 152.1 ns | 143.05 ns | 7.84 ns |  0.39 |    0.02 |    1 | 0.0167 |      - |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 693.4 ns | 129.63 ns | 7.11 ns |  1.78 |    0.02 |    4 | 0.1345 | 0.0019 |    2264 B |        3.37 |
