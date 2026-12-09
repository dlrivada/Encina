```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.38GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   523.2 ns |  15.07 ns |  0.83 ns |  1.00 |    0.00 |    2 | 0.0219 |     560 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,196.8 ns |  32.88 ns |  1.80 ns |  2.29 |    0.00 |    3 | 0.0610 |    1568 B |        2.80 |
| &#39;Analyze: data minimization only&#39;               |   545.4 ns |  90.42 ns |  4.96 ns |  1.04 |    0.01 |    2 | 0.0353 |     896 B |        1.60 |
| &#39;Validate: default privacy inspection&#39;          |   280.0 ns |  13.35 ns |  0.73 ns |  0.54 |    0.00 |    1 | 0.0110 |     280 B |        0.50 |
| &#39;Analyze: large field count (15 properties)&#39;    | 1,377.2 ns | 635.67 ns | 34.84 ns |  2.63 |    0.06 |    3 | 0.0896 |    2264 B |        4.04 |
