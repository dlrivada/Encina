```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean       | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|----------:|--------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   471.4 ns |  39.22 ns | 2.15 ns |  1.00 |    0.01 |    3 | 0.0067 |     560 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,006.8 ns | 103.85 ns | 5.69 ns |  2.14 |    0.01 |    4 | 0.0172 |    1568 B |        2.80 |
| &#39;Analyze: data minimization only&#39;               |   379.4 ns | 115.86 ns | 6.35 ns |  0.80 |    0.01 |    2 | 0.0105 |     896 B |        1.60 |
| &#39;Validate: default privacy inspection&#39;          |   184.2 ns |  18.86 ns | 1.03 ns |  0.39 |    0.00 |    1 | 0.0033 |     280 B |        0.50 |
| &#39;Analyze: large field count (15 properties)&#39;    |   935.9 ns | 158.46 ns | 8.69 ns |  1.99 |    0.02 |    4 | 0.0267 |    2264 B |        4.04 |
