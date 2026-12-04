```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 4.438 μs | 0.5556 μs | 0.0305 μs |  1.00 |    3 | 0.0687 | 0.0305 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 3.361 μs | 0.5588 μs | 0.0306 μs |  0.76 |    2 | 0.0420 | 0.0381 |    1104 B |        0.62 |
| &#39;AuditDPA (record audit)&#39;      | 1.318 μs | 0.3993 μs | 0.0219 μs |  0.30 |    1 | 0.0134 | 0.0114 |     368 B |        0.21 |
| &#39;RenewDPA (extend expiration)&#39; | 1.419 μs | 0.3845 μs | 0.0211 μs |  0.32 |    1 | 0.0153 | 0.0134 |     392 B |        0.22 |
| &#39;TerminateDPA (end agreement)&#39; | 1.204 μs | 0.3687 μs | 0.0202 μs |  0.27 |    1 | 0.0134 | 0.0114 |     360 B |        0.20 |
