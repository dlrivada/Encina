```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.52 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           |  9,352.9 ns | 525.04 ns | 28.78 ns | 16.23 |    0.14 |    2 | 0.0610 |      - |    5600 B |        7.00 |
| EncryptAuditEntry_Full_AllPii   | 22,019.3 ns | 591.99 ns | 32.45 ns | 38.21 |    0.31 |    3 | 0.4883 | 0.0305 |   41712 B |       52.14 |
| EncryptAuditEntry_Minimal_NoPii |    576.3 ns |  97.42 ns |  5.34 ns |  1.00 |    0.00 |    1 | 0.0095 |      - |     800 B |        1.00 |
