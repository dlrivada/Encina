```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       | 533.3 ns |  44.60 ns |  2.44 ns |  1.00 |    0.00 |    3 | 0.0401 |      - |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 939.7 ns | 142.06 ns |  7.79 ns |  1.76 |    0.01 |    4 | 0.1001 | 0.0010 |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               | 393.3 ns |  33.84 ns |  1.86 ns |  0.74 |    0.00 |    2 | 0.0534 |      - |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          | 199.6 ns |   9.13 ns |  0.50 ns |  0.37 |    0.00 |    1 | 0.0167 |      - |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 935.4 ns | 206.03 ns | 11.29 ns |  1.75 |    0.02 |    4 | 0.1345 | 0.0019 |    2264 B |        3.37 |
