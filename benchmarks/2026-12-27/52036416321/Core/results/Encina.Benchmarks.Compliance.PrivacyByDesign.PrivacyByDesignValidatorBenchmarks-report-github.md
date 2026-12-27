```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                          | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|---------:|---------:|-----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   538.5 ns |  1.20 ns |  1.68 ns |   538.3 ns |  1.00 |    0.00 |    3 | 0.0076 |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,026.4 ns | 14.03 ns | 19.67 ns | 1,015.6 ns |  1.91 |    0.04 |    4 | 0.0191 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               |   471.7 ns |  1.12 ns |  1.60 ns |   471.6 ns |  0.88 |    0.00 |    2 | 0.0105 |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          |   223.7 ns |  1.34 ns |  1.84 ns |   224.5 ns |  0.42 |    0.00 |    1 | 0.0033 |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 1,130.2 ns | 15.55 ns | 22.79 ns | 1,123.6 ns |  2.10 |    0.04 |    5 | 0.0267 |    2264 B |        3.37 |
