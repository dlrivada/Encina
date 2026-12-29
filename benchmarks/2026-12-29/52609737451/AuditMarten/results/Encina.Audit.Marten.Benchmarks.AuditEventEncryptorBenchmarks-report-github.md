```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           |  8,551.5 ns |   813.0 ns |  44.56 ns | 25.40 |    0.52 |    2 | 0.0610 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 21,040.8 ns | 1,849.4 ns | 101.37 ns | 62.49 |    1.28 |    3 | 0.4883 | 0.0305 |   41736 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    336.8 ns |   143.4 ns |   7.86 ns |  1.00 |    0.00 |    1 | 0.0091 |      - |     776 B |        1.00 |
