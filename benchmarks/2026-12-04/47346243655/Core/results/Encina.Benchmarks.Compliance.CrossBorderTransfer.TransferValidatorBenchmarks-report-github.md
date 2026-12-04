```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.393 μs | 0.5434 μs | 0.0298 μs |  1.00 |    0.00 |    1 | 0.0572 | 0.0267 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.538 μs | 2.7556 μs | 0.1510 μs |  1.90 |    0.06 |    2 | 0.1068 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 6.769 μs | 3.8205 μs | 0.2094 μs |  2.83 |    0.08 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.940 μs | 2.2509 μs | 0.1234 μs |  2.90 |    0.05 |    3 | 0.1755 | 0.0839 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 6.684 μs | 4.1397 μs | 0.2269 μs |  2.79 |    0.09 |    3 | 0.1755 | 0.0839 |    2944 B |        2.97 |
