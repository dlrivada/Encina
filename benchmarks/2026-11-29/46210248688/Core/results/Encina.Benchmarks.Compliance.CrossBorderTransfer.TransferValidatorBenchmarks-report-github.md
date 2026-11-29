```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.445 μs | 0.0176 μs | 0.0258 μs |  1.00 |    0.01 |    1 | 0.0114 | 0.0076 |   1.03 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.205 μs | 0.0821 μs | 0.1230 μs |  1.72 |    0.05 |    2 | 0.0191 | 0.0153 |   1.95 KB |        1.89 |
| &#39;Validate: SCC agreement&#39;                 | 6.959 μs | 0.1119 μs | 0.1605 μs |  2.85 |    0.07 |    4 | 0.0305 | 0.0229 |   2.58 KB |        2.50 |
| &#39;Validate: TIA (deep cascade)&#39;            | 7.287 μs | 0.1384 μs | 0.2072 μs |  2.98 |    0.09 |    4 | 0.0305 | 0.0229 |   2.89 KB |        2.80 |
| &#39;Validate: block (full cascade)&#39;          | 6.430 μs | 0.2061 μs | 0.3085 μs |  2.63 |    0.13 |    3 | 0.0305 | 0.0229 |   2.88 KB |        2.79 |
