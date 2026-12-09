```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.38GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 4.883 μs | 0.2179 μs | 0.0119 μs |  1.00 |    3 | 0.0687 | 0.0305 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 3.419 μs | 0.3667 μs | 0.0201 μs |  0.70 |    2 | 0.0420 | 0.0381 |    1104 B |        0.62 |
| &#39;AuditDPA (record audit)&#39;      | 1.357 μs | 0.7184 μs | 0.0394 μs |  0.28 |    1 | 0.0134 | 0.0114 |     368 B |        0.21 |
| &#39;RenewDPA (extend expiration)&#39; | 1.424 μs | 0.0818 μs | 0.0045 μs |  0.29 |    1 | 0.0153 | 0.0134 |     392 B |        0.22 |
| &#39;TerminateDPA (end agreement)&#39; | 1.240 μs | 0.2964 μs | 0.0162 μs |  0.25 |    1 | 0.0134 | 0.0114 |     360 B |        0.20 |
