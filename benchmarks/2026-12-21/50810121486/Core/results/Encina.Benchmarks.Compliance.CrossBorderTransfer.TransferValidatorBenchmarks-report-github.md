```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.915 μs | 0.9623 μs | 0.0527 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0095 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.087 μs | 0.5181 μs | 0.0284 μs |  1.61 |    0.04 |    2 | 0.0191 | 0.0153 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 4.615 μs | 2.8873 μs | 0.1583 μs |  2.41 |    0.09 |    3 | 0.0305 | 0.0229 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.042 μs | 3.5774 μs | 0.1961 μs |  2.63 |    0.11 |    3 | 0.0305 | 0.0229 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 4.862 μs | 2.5287 μs | 0.1386 μs |  2.54 |    0.09 |    3 | 0.0305 | 0.0229 |    2936 B |        2.96 |
