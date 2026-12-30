```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean       | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|----------:|--------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   532.0 ns |  59.81 ns | 3.28 ns |  1.00 |    0.00 |    2 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,003.3 ns | 141.36 ns | 7.75 ns |  1.89 |    0.02 |    3 | 0.0191 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               |   465.1 ns |  72.43 ns | 3.97 ns |  0.87 |    0.01 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          |   223.3 ns |   4.03 ns | 0.22 ns |  0.42 |    0.00 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 1,107.2 ns | 177.69 ns | 9.74 ns |  2.08 |    0.02 |    3 | 0.0267 |    2264 B |        3.37 |
