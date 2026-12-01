```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 15,032.2 ns |   513.35 ns |  28.14 ns | 24.99 |    0.11 |    2 | 0.2136 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 34,692.2 ns | 3,465.57 ns | 189.96 ns | 57.67 |    0.36 |    3 | 1.6479 | 0.1221 |   41736 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    601.5 ns |    49.80 ns |   2.73 ns |  1.00 |    0.00 |    1 | 0.0305 |      - |     776 B |        1.00 |
