```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 2,649.2 ns | 704.00 ns | 38.59 ns |  1.00 |    0.00 |    3 | 0.1030 | 0.0496 |    1776 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 1,905.7 ns | 994.59 ns | 54.52 ns |  0.72 |    0.02 |    2 | 0.0648 | 0.0324 |    1104 B |        0.62 |
| &#39;AuditDPA (record audit)&#39;      |   769.4 ns |  74.66 ns |  4.09 ns |  0.29 |    0.00 |    1 | 0.0219 | 0.0210 |     384 B |        0.22 |
| &#39;RenewDPA (extend expiration)&#39; |   837.8 ns | 536.74 ns | 29.42 ns |  0.32 |    0.01 |    1 | 0.0229 | 0.0219 |     408 B |        0.23 |
| &#39;TerminateDPA (end agreement)&#39; |   703.7 ns | 302.74 ns | 16.59 ns |  0.27 |    0.01 |    1 | 0.0210 | 0.0200 |     376 B |        0.21 |
