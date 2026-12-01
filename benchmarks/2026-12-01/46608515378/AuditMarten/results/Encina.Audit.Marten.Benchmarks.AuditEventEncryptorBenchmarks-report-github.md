```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 13,691.5 ns | 6,579.7 ns | 360.66 ns | 18.85 |    0.52 |    2 | 0.0610 |      - |    5600 B |        7.00 |
| EncryptAuditEntry_Full_AllPii   | 29,829.9 ns | 2,731.1 ns | 149.70 ns | 41.06 |    0.67 |    3 | 0.4883 | 0.0305 |   41712 B |       52.14 |
| EncryptAuditEntry_Minimal_NoPii |    726.7 ns |   239.2 ns |  13.11 ns |  1.00 |    0.00 |    1 | 0.0095 |      - |     800 B |        1.00 |
