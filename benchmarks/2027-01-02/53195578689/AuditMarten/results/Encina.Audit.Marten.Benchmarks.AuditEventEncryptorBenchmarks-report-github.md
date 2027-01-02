```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 15,108.9 ns | 475.16 ns | 26.04 ns | 34.97 |    0.14 |    2 | 0.3204 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 33,321.4 ns | 575.87 ns | 31.57 ns | 77.12 |    0.30 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    432.1 ns |  34.41 ns |  1.89 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
