```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean       | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------- |-----------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;ExecuteDPA (new agreement)&#39;   | 3,395.5 ns | 50.99 ns |  76.32 ns |  1.00 |    0.03 |    5 | 0.1030 | 0.0496 |    1840 B |        1.00 |
| &#39;AmendDPA (update terms)&#39;      | 2,118.8 ns | 77.10 ns | 113.01 ns |  0.62 |    0.04 |    4 | 0.0648 | 0.0305 |    1168 B |        0.63 |
| &#39;AuditDPA (record audit)&#39;      |   835.7 ns | 27.65 ns |  41.38 ns |  0.25 |    0.01 |    2 | 0.0219 | 0.0210 |     384 B |        0.21 |
| &#39;RenewDPA (extend expiration)&#39; |   915.1 ns | 31.53 ns |  47.19 ns |  0.27 |    0.01 |    3 | 0.0229 | 0.0219 |     408 B |        0.22 |
| &#39;TerminateDPA (end agreement)&#39; |   765.3 ns | 27.06 ns |  40.50 ns |  0.23 |    0.01 |    1 | 0.0210 | 0.0200 |     376 B |        0.20 |
