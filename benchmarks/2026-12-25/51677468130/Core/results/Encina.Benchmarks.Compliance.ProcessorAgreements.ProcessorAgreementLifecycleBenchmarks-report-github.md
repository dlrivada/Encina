```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 4.259 μs | 0.0574 μs | 0.0858 μs |  1.00 |    0.00 |    3 | 0.0992 | 0.0458 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 3.263 μs | 0.0499 μs | 0.0747 μs |  0.77 |    0.02 |    2 | 0.0648 | 0.0305 |    1168 B |        0.66 |
| &#39;AuditDPA (record audit)&#39;      | 1.288 μs | 0.0356 μs | 0.0532 μs |  0.30 |    0.01 |    1 | 0.0210 | 0.0191 |     400 B |        0.23 |
| &#39;RenewDPA (extend expiration)&#39; | 1.349 μs | 0.0297 μs | 0.0444 μs |  0.32 |    0.01 |    1 | 0.0229 | 0.0210 |     424 B |        0.24 |
| &#39;TerminateDPA (end agreement)&#39; | 1.221 μs | 0.0304 μs | 0.0436 μs |  0.29 |    0.01 |    1 | 0.0210 | 0.0191 |     392 B |        0.22 |
