```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   554.7 ns |  18.73 ns |  1.03 ns |  1.00 |    0.00 |    2 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,057.2 ns | 111.20 ns |  6.10 ns |  1.91 |    0.01 |    3 | 0.0191 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               |   487.5 ns |  28.78 ns |  1.58 ns |  0.88 |    0.00 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          |   228.9 ns |   8.18 ns |  0.45 ns |  0.41 |    0.00 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 1,165.1 ns | 277.25 ns | 15.20 ns |  2.10 |    0.02 |    3 | 0.0267 |    2264 B |        3.37 |
