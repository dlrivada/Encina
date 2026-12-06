```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 3,403.3 ns | 48.24 ns | 72.21 ns |  1.00 |    0.00 |    3 | 0.1030 | 0.0496 |    1840 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 2,455.9 ns | 46.42 ns | 69.48 ns |  0.72 |    0.03 |    2 | 0.0648 | 0.0305 |    1168 B |        0.63 |
| &#39;AuditDPA (record audit)&#39;      | 1,046.1 ns | 30.40 ns | 44.56 ns |  0.31 |    0.01 |    1 | 0.0210 | 0.0191 |     400 B |        0.22 |
| &#39;RenewDPA (extend expiration)&#39; | 1,120.4 ns | 29.87 ns | 43.79 ns |  0.33 |    0.01 |    1 | 0.0229 | 0.0210 |     424 B |        0.23 |
| &#39;TerminateDPA (end agreement)&#39; |   986.0 ns | 22.10 ns | 33.07 ns |  0.29 |    0.01 |    1 | 0.0210 | 0.0191 |     392 B |        0.21 |
