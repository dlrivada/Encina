```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.431 ns | 1.153 ns | 0.0632 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 46.241 ns | 4.957 ns | 0.2717 ns |  6.22 |    0.06 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 38.392 ns | 1.933 ns | 0.1060 ns |  5.17 |    0.04 | 0.0091 |     152 B |        6.33 |
