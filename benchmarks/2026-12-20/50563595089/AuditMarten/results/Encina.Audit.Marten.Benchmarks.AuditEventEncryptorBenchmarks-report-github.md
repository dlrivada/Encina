```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean        | Error     | StdDev      | Median      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|----------:|------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 15,935.8 ns | 176.21 ns |   241.20 ns | 16,067.7 ns | 34.54 |    0.56 |    2 | 0.3052 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 34,758.5 ns | 820.75 ns | 1,177.09 ns | 34,179.7 ns | 75.34 |    2.55 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    461.4 ns |   2.11 ns |     3.03 ns |    461.0 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
