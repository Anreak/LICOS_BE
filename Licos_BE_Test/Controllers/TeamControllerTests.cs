using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using licos_be.Controllers;
using licos_be.Interfaces.Services;
using licos_be.DTOs;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Licos_BE_Test.Controllers
{
    public class TeamControllerTests
    {
        private readonly Mock<ITeamService> _mockTeamService;
        private readonly TeamController _controller;
        
        // This is matching the hardcoded UserId in the TeamController for this particular lab
        private readonly Guid _currentUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

        public TeamControllerTests()
        {
            _mockTeamService = new Mock<ITeamService>();
            _controller = new TeamController(_mockTeamService.Object);
        }

        [Fact]
        public async Task CreateTeam_UTC_T01_ValidDraft_Returns201()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = "Code Ninjas",
                Description = "Our awesome new team"
            };
            
            var teamDto = new TeamDto 
            { 
                TeamId = Guid.NewGuid(), 
                TeamName = dto.TeamName, 
                CompetitionId = dto.CompetitionId 
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ReturnsAsync(teamDto);

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
            createdResult.StatusCode.Should().Be(201);
            createdResult.ActionName.Should().Be("GetTeam");
            createdResult.RouteValues.Should().ContainKey("id").WhoseValue.Should().Be(teamDto.TeamId);
            createdResult.Value.Should().BeEquivalentTo(teamDto);
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T02_NullTeamName_Returns400()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = string.Empty // Simulate Null/Empty as per matrix
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new InvalidOperationException("TeamName cannot be null or empty."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.StatusCode.Should().Be(400);
            badRequestResult.Value.Should().Be("TeamName cannot be null or empty.");
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T03_MaxTeamsReached_Returns400()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = "Code Ninjas"
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new InvalidOperationException("Max teams limit reached."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.StatusCode.Should().Be(400);
            badRequestResult.Value.Should().Be("Max teams limit reached.");
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T04_CompetitionEnded_Returns400()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = "Code Ninjas"
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new InvalidOperationException("Competition has ended or suspended."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.StatusCode.Should().Be(400);
            badRequestResult.Value.Should().Be("Competition has ended or suspended.");
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T05_NotTeamOnly_Returns400()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = "Code Ninjas"
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new InvalidOperationException("This competition does not support teams (IsTeamOnly=false)."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.StatusCode.Should().Be(400);
            badRequestResult.Value.Should().Be("This competition does not support teams (IsTeamOnly=false).");
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T06_InvalidCompetition_Returns404()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(), // Invalid/Not Exists
                TeamName = "Code Ninjas"
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new KeyNotFoundException("Competition not found."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var notFoundResult = result.Should().BeOfType<NotFoundResult>().Subject;
            notFoundResult.StatusCode.Should().Be(404);
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }

        [Fact]
        public async Task CreateTeam_UTC_T07_AlreadyInTeam_Returns400()
        {
            // Arrange
            var dto = new TeamCreateDto
            {
                CompetitionId = Guid.NewGuid(),
                TeamName = "Code Ninjas"
            };
            
            _mockTeamService.Setup(s => s.CreateTeamAsync(_currentUserId, dto))
                .ThrowsAsync(new InvalidOperationException("You are already part of a team for this competition."));

            // Act
            var result = await _controller.CreateTeam(dto);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.StatusCode.Should().Be(400);
            badRequestResult.Value.Should().Be("You are already part of a team for this competition.");
            
            _mockTeamService.Verify(s => s.CreateTeamAsync(_currentUserId, dto), Times.Once);
        }
    }
}
