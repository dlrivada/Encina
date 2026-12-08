```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.832 μs | 0.5583 μs | 0.0306 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.504 μs | 2.1800 μs | 0.1195 μs |  1.91 |    0.06 |    2 | 0.1106 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 5.639 μs | 4.8981 μs | 0.2685 μs |  3.08 |    0.13 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.627 μs | 1.9432 μs | 0.1065 μs |  3.07 |    0.07 |    3 | 0.1755 | 0.0839 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 5.710 μs | 4.8147 μs | 0.2639 μs |  3.12 |    0.13 |    3 | 0.1755 | 0.0839 |    2944 B |        2.97 |
