```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 3.955 μs | 3.5218 μs | 0.1930 μs |  1.00 |    0.00 |    3 | 0.0153 | 0.0076 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 2.862 μs | 0.4082 μs | 0.0224 μs |  0.72 |    0.03 |    2 | 0.0114 | 0.0076 |    1104 B |        0.62 |
| &#39;AuditDPA (record audit)&#39;      | 1.134 μs | 0.0537 μs | 0.0029 μs |  0.29 |    0.01 |    1 | 0.0038 | 0.0019 |     368 B |        0.21 |
| &#39;RenewDPA (extend expiration)&#39; | 1.236 μs | 1.5636 μs | 0.0857 μs |  0.31 |    0.02 |    1 | 0.0038 | 0.0019 |     392 B |        0.22 |
| &#39;TerminateDPA (end agreement)&#39; | 1.134 μs | 3.5328 μs | 0.1936 μs |  0.29 |    0.04 |    1 | 0.0038 | 0.0019 |     360 B |        0.20 |
