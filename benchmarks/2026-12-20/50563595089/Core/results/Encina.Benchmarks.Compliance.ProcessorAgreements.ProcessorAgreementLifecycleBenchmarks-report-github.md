```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 3.910 μs | 0.0313 μs | 0.0468 μs |  1.00 |    0.00 |    3 | 0.0191 | 0.0153 |    1840 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 2.643 μs | 0.0202 μs | 0.0297 μs |  0.68 |    0.01 |    2 | 0.0114 | 0.0076 |    1168 B |        0.63 |
| &#39;AuditDPA (record audit)&#39;      | 1.264 μs | 0.1524 μs | 0.2234 μs |  0.32 |    0.06 |    1 | 0.0038 | 0.0019 |     400 B |        0.22 |
| &#39;RenewDPA (extend expiration)&#39; | 1.188 μs | 0.1754 μs | 0.2515 μs |  0.30 |    0.06 |    1 | 0.0038 | 0.0019 |     424 B |        0.23 |
| &#39;TerminateDPA (end agreement)&#39; | 1.348 μs | 0.1512 μs | 0.2263 μs |  0.34 |    0.06 |    1 | 0.0038 | 0.0029 |     376 B |        0.20 |
