```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 4.044 μs | 0.1213 μs | 0.1815 μs |  1.00 |    0.00 |    3 | 0.0153 | 0.0076 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 2.884 μs | 0.0338 μs | 0.0507 μs |  0.71 |    0.03 |    2 | 0.0114 | 0.0076 |    1168 B |        0.66 |
| &#39;AuditDPA (record audit)&#39;      | 1.316 μs | 0.1975 μs | 0.2956 μs |  0.33 |    0.07 |    1 | 0.0038 | 0.0019 |     400 B |        0.23 |
| &#39;RenewDPA (extend expiration)&#39; | 1.454 μs | 0.1819 μs | 0.2722 μs |  0.36 |    0.07 |    1 | 0.0038 | 0.0019 |     424 B |        0.24 |
| &#39;TerminateDPA (end agreement)&#39; | 1.377 μs | 0.1617 μs | 0.2420 μs |  0.34 |    0.06 |    1 | 0.0038 | 0.0029 |     376 B |        0.21 |
