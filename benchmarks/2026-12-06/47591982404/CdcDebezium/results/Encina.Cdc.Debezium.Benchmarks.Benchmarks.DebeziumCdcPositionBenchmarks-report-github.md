```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.153 ns | 0.0904 ns | 0.1325 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 48.886 ns | 0.9912 ns | 1.4529 ns |  6.84 |    0.24 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 40.444 ns | 0.3497 ns | 0.5126 ns |  5.66 |    0.13 | 0.0091 |     152 B |        6.33 |
