```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method               | Job        | IterationCount | LaunchCount | Mean     | Error   | StdDev  | Ratio | Allocated | Alloc Ratio |
|--------------------- |----------- |--------------- |------------ |---------:|--------:|--------:|------:|----------:|------------:|
| Generate_WithShardId | Job-YFEFPZ | 10             | Default     | 243.6 ns | 0.07 ns | 0.04 ns |  1.00 |         - |          NA |
| GenerateAndGetValue  | Job-YFEFPZ | 10             | Default     | 243.6 ns | 0.05 ns | 0.03 ns |  1.00 |         - |          NA |
| Generate             | Job-YFEFPZ | 10             | Default     | 243.6 ns | 0.04 ns | 0.03 ns |  1.00 |         - |          NA |
| ExtractShardId       | Job-YFEFPZ | 10             | Default     | 243.6 ns | 0.07 ns | 0.03 ns |  1.00 |         - |          NA |
|                      |            |                |             |          |         |         |       |           |             |
| Generate_WithShardId | ShortRun   | 3              | 1           | 243.6 ns | 0.52 ns | 0.03 ns |  1.00 |         - |          NA |
| GenerateAndGetValue  | ShortRun   | 3              | 1           | 243.6 ns | 0.19 ns | 0.01 ns |  1.00 |         - |          NA |
| Generate             | ShortRun   | 3              | 1           | 243.6 ns | 0.45 ns | 0.02 ns |  1.00 |         - |          NA |
| ExtractShardId       | ShortRun   | 3              | 1           | 243.6 ns | 0.37 ns | 0.02 ns |  1.00 |         - |          NA |
