```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean       | Error     | StdDev  | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------ |-----------:|----------:|--------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: compliant request (fast path)&#39;       |   651.3 ns | 139.09 ns | 7.62 ns |  1.00 |    0.00 |    3 | 0.0401 |      - |     672 B |        1.00 |
| &#39;Validate: non-compliant (violations detected)&#39; | 1,196.4 ns |  75.79 ns | 4.15 ns |  1.84 |    0.02 |    4 | 0.0992 |      - |    1680 B |        2.50 |
| &#39;Analyze: data minimization only&#39;               |   497.7 ns |  36.33 ns | 1.99 ns |  0.76 |    0.01 |    2 | 0.0534 |      - |     896 B |        1.33 |
| &#39;Validate: default privacy inspection&#39;          |   246.7 ns |   5.12 ns | 0.28 ns |  0.38 |    0.00 |    1 | 0.0167 |      - |     280 B |        0.42 |
| &#39;Analyze: large field count (15 properties)&#39;    | 1,154.7 ns | 166.60 ns | 9.13 ns |  1.77 |    0.02 |    4 | 0.1335 | 0.0019 |    2264 B |        3.37 |
