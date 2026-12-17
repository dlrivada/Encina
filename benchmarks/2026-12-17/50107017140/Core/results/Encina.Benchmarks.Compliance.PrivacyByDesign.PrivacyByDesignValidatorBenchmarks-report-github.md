```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|--------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 272.7 ns |  44.09 ns | 2.42 ns |  1.00 |    0.00 |    2 | 0.0334 |      - |     560 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 523.3 ns | 127.90 ns | 7.01 ns |  1.92 |    0.03 |    3 | 0.0935 | 0.0010 |    1568 B |        2.80 |
| &#39;Analyze: data minimization only&#39;               | 237.4 ns |  23.06 ns | 1.26 ns |  0.87 |    0.01 |    2 | 0.0534 | 0.0002 |     896 B |        1.60 |
| &#39;Validate: default privacy inspection&#39;          | 122.9 ns |  71.28 ns | 3.91 ns |  0.45 |    0.01 |    1 | 0.0167 |      - |     280 B |        0.50 |
| &#39;Analyze: large field count (15 properties)&#39;    | 596.1 ns | 157.76 ns | 8.65 ns |  2.19 |    0.03 |    3 | 0.1345 | 0.0019 |    2264 B |        4.04 |
